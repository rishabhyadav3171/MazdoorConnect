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
[Route("api/workers")]
[Authorize(Roles = Roles.Worker)]
public class WorkersController : ControllerBase
{
    private readonly AppDbContext _db;

    public WorkersController(AppDbContext db)
    {
        _db = db;
    }

    // Token ke andar "sub" claim me UserId hota hai
    private int CurrentUserId => int.Parse(User.FindFirst("sub")!.Value);

    [HttpGet("profile")]
    public async Task<ActionResult<WorkerProfileDto>> GetProfile()
    {
        var profile = await _db.WorkerProfiles
            .AsNoTracking()
            .Include(w => w.Skills)
            .FirstOrDefaultAsync(w => w.UserId == CurrentUserId);

        if (profile is null)
            return NotFound(new ApiError { Message = "प्रोफ़ाइल अभी बनी नहीं है।" });

        return Ok(ToDto(profile));
    }

    [HttpPut("profile")]
    public async Task<ActionResult<WorkerProfileDto>> SaveProfile(SaveWorkerProfileRequest request)
    {
        var name = request.Name.Trim();
        var area = request.Area.Trim();

        if (name.Length < 2 || name.Length > 60)
            return BadRequest(new ApiError { Message = "नाम 2 से 60 अक्षर का होना चाहिए।" });

        if (area.Length > 100)
            return BadRequest(new ApiError { Message = "इलाके का नाम बहुत लंबा है।" });

        if (request.ExperienceYears is < 0 or > 60)
            return BadRequest(new ApiError { Message = "अनुभव 0 से 60 साल के बीच होना चाहिए।" });

        var skillIds = request.SkillIds.Distinct().ToList();

        if (skillIds.Count == 0)
            return BadRequest(new ApiError { Message = "कम से कम एक स्किल चुनें।" });

        var validSkillCount = await _db.Skills.CountAsync(s => skillIds.Contains(s.SkillId));
        if (validSkillCount != skillIds.Count)
            return BadRequest(new ApiError { Message = "चुनी हुई स्किल सही नहीं है।" });

        var profile = await _db.WorkerProfiles
            .Include(w => w.Skills)
            .FirstOrDefaultAsync(w => w.UserId == CurrentUserId);

        if (profile is null)
        {
            profile = new WorkerProfile { UserId = CurrentUserId };
            _db.WorkerProfiles.Add(profile);
        }

        profile.Name = name;
        profile.Area = area;
        profile.Latitude = request.Latitude;
        profile.Longitude = request.Longitude;
        profile.ExperienceYears = request.ExperienceYears;

        // Purani skill jo ab nahi chahiye, unhe hatao. Nayi jo chahiye, unhe jodo.
        profile.Skills.RemoveAll(ws => !skillIds.Contains(ws.SkillId));

        var existingIds = profile.Skills.Select(ws => ws.SkillId).ToHashSet();
        foreach (var skillId in skillIds.Where(id => !existingIds.Contains(id)))
            profile.Skills.Add(new WorkerSkill { SkillId = skillId });

        await _db.SaveChangesAsync();

        return Ok(ToDto(profile));
    }

    [HttpPut("availability")]
    public async Task<ActionResult<WorkerProfileDto>> SetAvailability(SetAvailabilityRequest request)
    {
        var profile = await _db.WorkerProfiles
            .Include(w => w.Skills)
            .FirstOrDefaultAsync(w => w.UserId == CurrentUserId);

        if (profile is null)
            return BadRequest(new ApiError { Message = "पहले अपनी प्रोफ़ाइल बनाएँ।" });

        profile.IsAvailableToday = request.IsAvailable;
        profile.AvailabilityUpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(ToDto(profile));
    }

    private static WorkerProfileDto ToDto(WorkerProfile p) => new()
    {
        WorkerId = p.WorkerId,
        Name = p.Name,
        Area = p.Area,
        Latitude = p.Latitude,
        Longitude = p.Longitude,
        ExperienceYears = p.ExperienceYears,
        // Switch tabhi ON dikhe jab wo aaj (India ke hisaab se) dabaya gaya ho
        IsAvailableToday = p.IsAvailableToday && IndiaTime.IsToday(p.AvailabilityUpdatedAt),
        AvgRating = p.AvgRating,
        SkillIds = p.Skills.Select(s => s.SkillId).ToList()
    };
}
