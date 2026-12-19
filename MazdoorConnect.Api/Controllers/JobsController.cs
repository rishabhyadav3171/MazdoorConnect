using MazdoorConnect.Api.Data;
using MazdoorConnect.Api.Entities;
using MazdoorConnect.Api.Services;
using MazdoorConnect.Shared.Constants;
using MazdoorConnect.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MazdoorConnect.Api.Controllers;

[ApiController]
[Route("api/jobs")]
[Authorize]
public class JobsController : ControllerBase
{
    private readonly AppDbContext _db;

    public JobsController(AppDbContext db)
    {
        _db = db;
    }

    private int CurrentUserId => int.Parse(User.FindFirst("sub")!.Value);

    // ================= BUILDER =================

    // ---------- Naya kaam dalna ----------
    [HttpPost]
    [Authorize(Roles = Roles.Builder)]
    public async Task<ActionResult<JobDto>> Create(CreateJobRequest request)
    {
        var builder = await _db.BuilderProfiles.FirstOrDefaultAsync(b => b.UserId == CurrentUserId);
        if (builder is null)
            return BadRequest(new ApiError { Message = "पहले अपनी प्रोफ़ाइल बनाएँ।" });

        var skill = await _db.Skills.FirstOrDefaultAsync(s => s.SkillId == request.SkillId);
        if (skill is null)
            return BadRequest(new ApiError { Message = "चुनी हुई स्किल सही नहीं है।" });

        if (request.WorkersNeeded is < 1 or > 100)
            return BadRequest(new ApiError { Message = "लोगों की संख्या 1 से 100 के बीच होनी चाहिए।" });

        if (request.Days is < 1 or > 365)
            return BadRequest(new ApiError { Message = "दिन 1 से 365 के बीच होने चाहिए।" });

        if (request.DailyWage is <= 0 or > 50000)
            return BadRequest(new ApiError { Message = "दिन की मजदूरी सही नहीं है।" });

        var today = IndiaTime.Today;
        var startDate = request.StartDate.Date;
        if (startDate < today || startDate > today.AddDays(90))
            return BadRequest(new ApiError { Message = "तारीख आज से अगले 90 दिन के अंदर की होनी चाहिए।" });

        if (request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180
            || (request.Latitude == 0 && request.Longitude == 0))
            return BadRequest(new ApiError { Message = "काम की जगह सही नहीं है।" });

        var address = request.Address.Trim();
        if (address.Length < 3 || address.Length > 200)
            return BadRequest(new ApiError { Message = "पता 3 से 200 अक्षर का होना चाहिए।" });

        var job = new Job
        {
            Builder = builder,
            Skill = skill,
            WorkersNeeded = request.WorkersNeeded,
            StartDate = startDate,
            Days = request.Days,
            DailyWage = request.DailyWage,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Address = address,
            Status = JobStatus.Open,
            CreatedAt = DateTime.UtcNow
        };

        _db.Jobs.Add(job);
        await _db.SaveChangesAsync();

        return Ok(Map<JobDto>(job));
    }

    // ---------- Mere kaam (aavedan ginti ke saath) ----------
    [HttpGet]
    [Authorize(Roles = Roles.Builder)]
    public async Task<ActionResult<List<JobDto>>> GetMine()
    {
        var jobs = await _db.Jobs
            .AsNoTracking()
            .Include(j => j.Skill)
            .Include(j => j.Builder)
            .Where(j => j.Builder.UserId == CurrentUserId)
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync();

        var jobIds = jobs.Select(j => j.JobId).ToList();

        var counts = await _db.JobApplications
            .AsNoTracking()
            .Where(a => jobIds.Contains(a.JobId))
            .GroupBy(a => a.JobId)
            .Select(g => new
            {
                JobId = g.Key,
                Applicants = g.Count(),
                Selected = g.Count(a => a.Status == ApplicationStatus.Selected)
            })
            .ToListAsync();

        var countMap = counts.ToDictionary(c => c.JobId);

        var result = new List<JobDto>();
        foreach (var job in jobs)
        {
            var dto = Map<JobDto>(job);

            if (countMap.TryGetValue(job.JobId, out var c))
            {
                dto.ApplicantCount = c.Applicants;
                dto.SelectedCount = c.Selected;
            }

            result.Add(dto);
        }

        return Ok(result);
    }

    // ---------- Is kaam ke aavedan ----------
    [HttpGet("{id:int}/applicants")]
    [Authorize(Roles = Roles.Builder)]
    public async Task<ActionResult<List<ApplicantDto>>> Applicants(int id)
    {
        var owned = await _db.Jobs
            .AsNoTracking()
            .AnyAsync(j => j.JobId == id && j.Builder.UserId == CurrentUserId);

        if (!owned)
            return NotFound(new ApiError { Message = "यह काम नहीं मिला।" });

        return Ok(await BuildApplicantsAsync(id));
    }

    // ---------- Mazdoor chunna ----------
    [HttpPost("{id:int}/select-worker")]
    [Authorize(Roles = Roles.Builder)]
    public async Task<ActionResult<List<ApplicantDto>>> SelectWorker(int id, SelectWorkerRequest request)
    {
        var job = await _db.Jobs
            .Include(j => j.Builder)
            .FirstOrDefaultAsync(j => j.JobId == id && j.Builder.UserId == CurrentUserId);

        if (job is null)
            return NotFound(new ApiError { Message = "यह काम नहीं मिला।" });

        if (job.Status != JobStatus.Open)
            return BadRequest(new ApiError { Message = "इस काम में अब नए मजदूर नहीं चुने जा सकते।" });

        var applications = await _db.JobApplications.Where(a => a.JobId == id).ToListAsync();

        var target = applications.FirstOrDefault(a => a.ApplicationId == request.ApplicationId);
        if (target is null)
            return BadRequest(new ApiError { Message = "यह आवेदन इस काम का नहीं है।" });

        if (target.Status != ApplicationStatus.Applied)
            return BadRequest(new ApiError { Message = "इस मजदूर पर पहले ही फ़ैसला हो चुका है।" });

        var selectedCount = applications.Count(a => a.Status == ApplicationStatus.Selected);
        if (selectedCount >= job.WorkersNeeded)
            return BadRequest(new ApiError { Message = "ज़रूरी लोग पहले ही चुने जा चुके हैं।" });

        target.Status = ApplicationStatus.Selected;
        selectedCount++;

        // Zaroori log poore ho gaye: kaam chalu, baaki aavedan band
        if (selectedCount >= job.WorkersNeeded)
        {
            job.Status = JobStatus.InProgress;

            foreach (var other in applications.Where(a => a.Status == ApplicationStatus.Applied))
                other.Status = ApplicationStatus.Rejected;
        }

        await _db.SaveChangesAsync();

        return Ok(await BuildApplicantsAsync(id));
    }

    // ---------- Kaam poora ----------
    [HttpPut("{id:int}/complete")]
    [Authorize(Roles = Roles.Builder)]
    public async Task<ActionResult<JobDto>> Complete(int id)
    {
        var job = await _db.Jobs
            .Include(j => j.Skill)
            .Include(j => j.Builder)
            .FirstOrDefaultAsync(j => j.JobId == id && j.Builder.UserId == CurrentUserId);

        if (job is null)
            return NotFound(new ApiError { Message = "यह काम नहीं मिला।" });

        if (job.Status is not (JobStatus.Open or JobStatus.InProgress))
            return BadRequest(new ApiError { Message = "यह काम पहले ही बंद हो चुका है।" });

        var selectedCount = await _db.JobApplications
            .CountAsync(a => a.JobId == id && a.Status == ApplicationStatus.Selected);

        if (selectedCount == 0)
            return BadRequest(new ApiError { Message = "पहले कम से कम एक मजदूर चुनें।" });

        job.Status = JobStatus.Completed;

        // Jin par फ़ैसला नहीं हुआ था, उन्हें बंद कर दो
        await _db.JobApplications
            .Where(a => a.JobId == id && a.Status == ApplicationStatus.Applied)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, ApplicationStatus.Rejected));

        await _db.SaveChangesAsync();

        var dto = Map<JobDto>(job);
        dto.SelectedCount = selectedCount;
        return Ok(dto);
    }

    // ================= WORKER =================

    // ---------- Aaspaas ke kaam ----------
    [HttpGet("nearby")]
    [Authorize(Roles = Roles.Worker)]
    public async Task<ActionResult<List<NearbyJobDto>>> Nearby([FromQuery] double radiusKm = 10)
    {
        radiusKm = Math.Clamp(radiusKm, 1, 50);

        var worker = await _db.WorkerProfiles
            .AsNoTracking()
            .Include(w => w.Skills)
            .FirstOrDefaultAsync(w => w.UserId == CurrentUserId);

        if (worker is null)
            return BadRequest(new ApiError { Message = "पहले अपनी प्रोफ़ाइल बनाएँ।" });

        if (worker.Latitude is null || worker.Longitude is null)
            return BadRequest(new ApiError { Message = "प्रोफ़ाइल में \"मेरी जगह लें\" दबाकर अपनी जगह जोड़ें।" });

        var lat = worker.Latitude.Value;
        var lon = worker.Longitude.Value;
        var skillIds = worker.Skills.Select(s => s.SkillId).ToList();
        var box = GeoHelper.BoundingBox(lat, lon, radiusKm);
        var today = IndiaTime.Today;

        // Pehle database se sirf "dabbe" ke andar ke kaam
        var candidates = await _db.Jobs
            .AsNoTracking()
            .Include(j => j.Skill)
            .Include(j => j.Builder)
            .Where(j => j.Status == JobStatus.Open
                        && j.StartDate >= today
                        && skillIds.Contains(j.SkillId)
                        && j.Latitude >= box.MinLat && j.Latitude <= box.MaxLat
                        && j.Longitude >= box.MinLon && j.Longitude <= box.MaxLon)
            .ToListAsync();

        // Phir exact doori nikalkar radius se bahar wale hatao aur paas wale pehle
        var result = candidates
            .Select(j => new { Job = j, Distance = GeoHelper.DistanceKm(lat, lon, j.Latitude, j.Longitude) })
            .Where(x => x.Distance <= radiusKm)
            .OrderBy(x => x.Distance)
            .ThenBy(x => x.Job.StartDate)
            .Select(x =>
            {
                var dto = Map<NearbyJobDto>(x.Job);
                dto.DistanceKm = Math.Round(x.Distance, 1);
                return dto;
            })
            .ToList();

        // Kin kaam par is mazdoor ne pehle hi aavedan kar rakha hai
        var resultIds = result.Select(r => r.JobId).ToList();
        var appliedIds = await _db.JobApplications
            .AsNoTracking()
            .Where(a => a.WorkerId == worker.WorkerId && resultIds.Contains(a.JobId))
            .Select(a => a.JobId)
            .ToListAsync();

        foreach (var dto in result)
            dto.HasApplied = appliedIds.Contains(dto.JobId);

        return Ok(result);
    }

    // ---------- Haan, main aaunga ----------
    [HttpPost("{id:int}/apply")]
    [Authorize(Roles = Roles.Worker)]
    public async Task<ActionResult<MyApplicationDto>> Apply(int id)
    {
        var worker = await _db.WorkerProfiles
            .Include(w => w.Skills)
            .FirstOrDefaultAsync(w => w.UserId == CurrentUserId);

        if (worker is null)
            return BadRequest(new ApiError { Message = "पहले अपनी प्रोफ़ाइल बनाएँ।" });

        var job = await _db.Jobs
            .Include(j => j.Skill)
            .Include(j => j.Builder)
            .FirstOrDefaultAsync(j => j.JobId == id);

        if (job is null)
            return NotFound(new ApiError { Message = "यह काम नहीं मिला।" });

        if (job.Status != JobStatus.Open || job.StartDate < IndiaTime.Today)
            return BadRequest(new ApiError { Message = "यह काम अब खुला नहीं है।" });

        if (!worker.Skills.Any(s => s.SkillId == job.SkillId))
            return BadRequest(new ApiError { Message = "यह काम आपकी स्किल का नहीं है।" });

        var alreadyApplied = await _db.JobApplications
            .AnyAsync(a => a.JobId == id && a.WorkerId == worker.WorkerId);

        if (alreadyApplied)
            return BadRequest(new ApiError { Message = "आप इस काम के लिए पहले ही आवेदन कर चुके हैं।" });

        var application = new JobApplication { Job = job, Worker = worker };
        _db.JobApplications.Add(application);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Do request ek saath aayi aur unique index ne duplicate roka
            return BadRequest(new ApiError { Message = "आप इस काम के लिए पहले ही आवेदन कर चुके हैं।" });
        }

        return Ok(new MyApplicationDto
        {
            ApplicationId = application.ApplicationId,
            Status = application.Status,
            AppliedAt = application.AppliedAt,
            Job = Map<JobDto>(job)
        });
    }

    // ---------- Mere aavedan ----------
    [HttpGet("applied")]
    [Authorize(Roles = Roles.Worker)]
    public async Task<ActionResult<List<MyApplicationDto>>> Applied()
    {
        var worker = await _db.WorkerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.UserId == CurrentUserId);

        if (worker is null)
            return Ok(new List<MyApplicationDto>());

        var applications = await _db.JobApplications
            .AsNoTracking()
            .Include(a => a.Job).ThenInclude(j => j.Skill)
            .Include(a => a.Job).ThenInclude(j => j.Builder)
            .Where(a => a.WorkerId == worker.WorkerId)
            .OrderByDescending(a => a.AppliedAt)
            .ToListAsync();

        // Builder ka mobile number sirf unke liye jinhe chuna gaya
        var builderUserIds = applications
            .Where(a => a.Status == ApplicationStatus.Selected)
            .Select(a => a.Job.Builder.UserId)
            .Distinct()
            .ToList();

        var mobiles = await _db.Users
            .AsNoTracking()
            .Where(u => builderUserIds.Contains(u.UserId))
            .ToDictionaryAsync(u => u.UserId, u => u.MobileNumber);

        var result = new List<MyApplicationDto>();
        foreach (var a in applications)
        {
            result.Add(new MyApplicationDto
            {
                ApplicationId = a.ApplicationId,
                Status = a.Status,
                AppliedAt = a.AppliedAt,
                Job = Map<JobDto>(a.Job),
                BuilderMobile = a.Status == ApplicationStatus.Selected
                    ? mobiles.GetValueOrDefault(a.Job.Builder.UserId)
                    : null
            });
        }

        return Ok(result);
    }

    // ================= madad ke methods =================

    private async Task<List<ApplicantDto>> BuildApplicantsAsync(int jobId)
    {
        var applications = await _db.JobApplications
            .AsNoTracking()
            .Include(a => a.Worker).ThenInclude(w => w.Skills)
            .Where(a => a.JobId == jobId)
            .ToListAsync();

        // Mobile number sirf chune hue mazdooron ka
        var selectedUserIds = applications
            .Where(a => a.Status == ApplicationStatus.Selected)
            .Select(a => a.Worker.UserId)
            .ToList();

        var mobiles = await _db.Users
            .AsNoTracking()
            .Where(u => selectedUserIds.Contains(u.UserId))
            .ToDictionaryAsync(u => u.UserId, u => u.MobileNumber);

        return applications
            .OrderBy(a => a.Status == ApplicationStatus.Selected ? 0
                        : a.Status == ApplicationStatus.Applied ? 1 : 2)
            .ThenByDescending(a => a.Worker.AvgRating)
            .ThenBy(a => a.AppliedAt)
            .Select(a => new ApplicantDto
            {
                ApplicationId = a.ApplicationId,
                WorkerId = a.WorkerId,
                Name = a.Worker.Name,
                Area = a.Worker.Area,
                ExperienceYears = a.Worker.ExperienceYears,
                AvgRating = a.Worker.AvgRating,
                SkillIds = a.Worker.Skills.Select(s => s.SkillId).ToList(),
                Status = a.Status,
                AppliedAt = a.AppliedAt,
                MobileNumber = a.Status == ApplicationStatus.Selected
                    ? mobiles.GetValueOrDefault(a.Worker.UserId)
                    : null
            })
            .ToList();
    }

    // Job entity ko DTO me badalta hai. T JobDto ho ya NearbyJobDto, dono chalta hai.
    private static T Map<T>(Job j) where T : JobDto, new() => new()
    {
        JobId = j.JobId,
        SkillId = j.SkillId,
        SkillNameHindi = j.Skill.NameHindi,
        SkillIconName = j.Skill.IconName,
        WorkersNeeded = j.WorkersNeeded,
        StartDate = j.StartDate,
        Days = j.Days,
        DailyWage = j.DailyWage,
        Latitude = j.Latitude,
        Longitude = j.Longitude,
        Address = j.Address,
        Status = j.Status,
        CreatedAt = j.CreatedAt,
        BuilderName = j.Builder.Name,
        BuilderRating = j.Builder.AvgRating
    };
}