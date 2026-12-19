using MazdoorConnect.Api.Data;
using MazdoorConnect.Api.Entities;
using MazdoorConnect.Shared.Constants;
using MazdoorConnect.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MazdoorConnect.Api.Controllers;

[ApiController]
[Route("api/ratings")]
[Authorize]
public class RatingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RatingsController(AppDbContext db)
    {
        _db = db;
    }

    private int CurrentUserId => int.Parse(User.FindFirst("sub")!.Value);
    private string? CurrentRole => User.FindFirst("role")?.Value;

    private sealed record PendingRow(
        int JobId, int ToUserId, string ToName, string ToRole, string SkillNameHindi, DateTime StartDate);

    // ---------- Kin ko rating dena baaki hai ----------
    [HttpGet("pending")]
    public async Task<ActionResult<List<RatingTaskDto>>> Pending()
    {
        List<PendingRow> rows;

        if (CurrentRole == Roles.Builder)
        {
            // Mere pure hue kaam ke chune hue mazdoor
            rows = await _db.JobApplications
                .AsNoTracking()
                .Where(a => a.Status == ApplicationStatus.Selected
                            && a.Job.Status == JobStatus.Completed
                            && a.Job.Builder.UserId == CurrentUserId)
                .Select(a => new PendingRow(
                    a.JobId, a.Worker.UserId, a.Worker.Name, Roles.Worker,
                    a.Job.Skill.NameHindi, a.Job.StartDate))
                .ToListAsync();
        }
        else if (CurrentRole == Roles.Worker)
        {
            // Jin pure hue kaam me mujhe chuna gaya, unke builder
            rows = await _db.JobApplications
                .AsNoTracking()
                .Where(a => a.Status == ApplicationStatus.Selected
                            && a.Job.Status == JobStatus.Completed
                            && a.Worker.UserId == CurrentUserId)
                .Select(a => new PendingRow(
                    a.JobId, a.Job.Builder.UserId, a.Job.Builder.Name, Roles.Builder,
                    a.Job.Skill.NameHindi, a.Job.StartDate))
                .ToListAsync();
        }
        else
        {
            return Ok(new List<RatingTaskDto>());
        }

        // Jinko main pehle hi rating de chuka hu, unhe hata do
        var given = await _db.Ratings
            .AsNoTracking()
            .Where(r => r.FromUserId == CurrentUserId)
            .Select(r => new { r.JobId, r.ToUserId })
            .ToListAsync();

        var givenSet = given.Select(g => (g.JobId, g.ToUserId)).ToHashSet();

        var tasks = rows
            .Where(r => !givenSet.Contains((r.JobId, r.ToUserId)))
            .OrderByDescending(r => r.StartDate)
            .Select(r => new RatingTaskDto
            {
                JobId = r.JobId,
                ToUserId = r.ToUserId,
                ToName = r.ToName,
                ToRole = r.ToRole,
                SkillNameHindi = r.SkillNameHindi,
                StartDate = r.StartDate
            })
            .ToList();

        return Ok(tasks);
    }

    // ---------- Rating dena ----------
    [HttpPost]
    public async Task<IActionResult> Create(CreateRatingRequest request)
    {
        if (request.Stars is < 1 or > 5)
            return BadRequest(new ApiError { Message = "रेटिंग 1 से 5 तारों के बीच होनी चाहिए।" });

        var comment = (request.Comment ?? string.Empty).Trim();
        if (comment.Length > 200)
            return BadRequest(new ApiError { Message = "टिप्पणी 200 अक्षर से छोटी रखें।" });

        var job = await _db.Jobs
            .Include(j => j.Builder)
            .FirstOrDefaultAsync(j => j.JobId == request.JobId);

        if (job is null)
            return NotFound(new ApiError { Message = "यह काम नहीं मिला।" });

        if (job.Status != JobStatus.Completed)
            return BadRequest(new ApiError { Message = "रेटिंग सिर्फ़ पूरे हुए काम पर दी जा सकती है।" });

        // Kaun kise rating de sakta hai, ye server tay karta hai
        var allowed = false;

        if (CurrentRole == Roles.Builder)
        {
            allowed = job.Builder.UserId == CurrentUserId
                      && await _db.JobApplications.AnyAsync(a =>
                            a.JobId == job.JobId
                            && a.Status == ApplicationStatus.Selected
                            && a.Worker.UserId == request.ToUserId);
        }
        else if (CurrentRole == Roles.Worker)
        {
            allowed = request.ToUserId == job.Builder.UserId
                      && await _db.JobApplications.AnyAsync(a =>
                            a.JobId == job.JobId
                            && a.Status == ApplicationStatus.Selected
                            && a.Worker.UserId == CurrentUserId);
        }

        if (!allowed)
            return BadRequest(new ApiError { Message = "आप इस व्यक्ति को रेटिंग नहीं दे सकते।" });

        var alreadyGiven = await _db.Ratings.AnyAsync(r =>
            r.JobId == job.JobId
            && r.FromUserId == CurrentUserId
            && r.ToUserId == request.ToUserId);

        if (alreadyGiven)
            return BadRequest(new ApiError { Message = "आप पहले ही रेटिंग दे चुके हैं।" });

        _db.Ratings.Add(new Rating
        {
            JobId = job.JobId,
            FromUserId = CurrentUserId,
            ToUserId = request.ToUserId,
            Stars = request.Stars,
            Comment = comment,
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Do request ek saath aayi aur unique index ne duplicate roka
            return BadRequest(new ApiError { Message = "आप पहले ही रेटिंग दे चुके हैं।" });
        }

        await RefreshAverageAsync(request.ToUserId);

        return NoContent();
    }

    // ---------- Mujhe mili hui ratings ----------
    [HttpGet("received")]
    public async Task<ActionResult<MyRatingsDto>> Received()
    {
        var items = await _db.Ratings
            .AsNoTracking()
            .Where(r => r.ToUserId == CurrentUserId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new { r.Stars, r.Comment, r.CreatedAt, r.JobId, r.FromUserId })
            .ToListAsync();

        var jobIds = items.Select(i => i.JobId).Distinct().ToList();
        var skills = await _db.Jobs
            .AsNoTracking()
            .Where(j => jobIds.Contains(j.JobId))
            .Select(j => new { j.JobId, Name = j.Skill.NameHindi })
            .ToDictionaryAsync(x => x.JobId, x => x.Name);

        // Rating dene wale ka naam: wo mazdoor ho sakta hai ya builder
        var fromIds = items.Select(i => i.FromUserId).Distinct().ToList();
        var names = new Dictionary<int, string>();

        var workerNames = await _db.WorkerProfiles
            .AsNoTracking()
            .Where(w => fromIds.Contains(w.UserId))
            .Select(w => new { w.UserId, w.Name })
            .ToListAsync();
        foreach (var w in workerNames)
            names[w.UserId] = w.Name;

        var builderNames = await _db.BuilderProfiles
            .AsNoTracking()
            .Where(b => fromIds.Contains(b.UserId))
            .Select(b => new { b.UserId, b.Name })
            .ToListAsync();
        foreach (var b in builderNames)
            names[b.UserId] = b.Name;

        var dto = new MyRatingsDto
        {
            Count = items.Count,
            AverageStars = items.Count == 0 ? 0 : Math.Round((decimal)items.Average(i => i.Stars), 1),
            Items = items.Select(i => new ReceivedRatingDto
            {
                Stars = i.Stars,
                Comment = i.Comment,
                FromName = names.GetValueOrDefault(i.FromUserId) ?? "-",
                SkillNameHindi = skills.GetValueOrDefault(i.JobId) ?? string.Empty,
                CreatedAt = i.CreatedAt
            }).ToList()
        };

        return Ok(dto);
    }

    // Is insaan ki sabhi ratings ka average nikalkar uski profile me rakhta hai
    private async Task RefreshAverageAsync(int toUserId)
    {
        var average = await _db.Ratings
            .Where(r => r.ToUserId == toUserId)
            .AverageAsync(r => (double?)r.Stars) ?? 0;

        var rounded = (decimal)Math.Round(average, 2);

        // Insaan ya to mazdoor hai ya builder, isliye dono me try; ek hi match hoga
        await _db.WorkerProfiles
            .Where(w => w.UserId == toUserId)
            .ExecuteUpdateAsync(s => s.SetProperty(w => w.AvgRating, rounded));

        await _db.BuilderProfiles
            .Where(b => b.UserId == toUserId)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.AvgRating, rounded));
    }
}