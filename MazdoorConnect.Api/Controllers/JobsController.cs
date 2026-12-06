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

    // ---------- Builder: naya kaam dalna ----------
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

    // ---------- Builder: mere kaam ----------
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

        return Ok(jobs.Select(j => Map<JobDto>(j)).ToList());
    }

    // ---------- Mazdoor: aaspaas ke kaam ----------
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

        return Ok(result);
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
        BuilderName = j.Builder.Name
    };
}