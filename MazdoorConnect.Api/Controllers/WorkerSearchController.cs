using MazdoorConnect.Api.Data;
using MazdoorConnect.Api.Services;
using MazdoorConnect.Shared.Constants;
using MazdoorConnect.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MazdoorConnect.Api.Controllers;

[ApiController]
[Route("api/workers/nearby")]
[Authorize(Roles = Roles.Builder)]
public class WorkerSearchController : ControllerBase
{
    private readonly AppDbContext _db;

    public WorkerSearchController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<NearbyWorkerDto>>> Get(
        [FromQuery] double lat,
        [FromQuery] double lng,
        [FromQuery] int? skillId,
        [FromQuery] double radiusKm = 10)
    {
        if (lat is < -90 or > 90 || lng is < -180 or > 180 || (lat == 0 && lng == 0))
            return BadRequest(new ApiError { Message = "जगह सही नहीं है।" });

        radiusKm = Math.Clamp(radiusKm, 1, 50);
        var box = GeoHelper.BoundingBox(lat, lng, radiusKm);

        var query = _db.WorkerProfiles
            .AsNoTracking()
            .Include(w => w.Skills)
            .Where(w => w.IsAvailableToday
                        && w.Latitude != null && w.Longitude != null
                        && w.Latitude >= box.MinLat && w.Latitude <= box.MaxLat
                        && w.Longitude >= box.MinLon && w.Longitude <= box.MaxLon);

        if (skillId is not null)
            query = query.Where(w => w.Skills.Any(s => s.SkillId == skillId));

        var workers = await query.ToListAsync();

        var result = workers
            .Where(w => IndiaTime.IsToday(w.AvailabilityUpdatedAt))
            .Select(w => new { Worker = w, Distance = GeoHelper.DistanceKm(lat, lng, w.Latitude!.Value, w.Longitude!.Value) })
            .Where(x => x.Distance <= radiusKm)
            .OrderByDescending(x => x.Worker.AvgRating)
            .ThenBy(x => x.Distance)
            .Select(x => new NearbyWorkerDto
            {
                WorkerId = x.Worker.WorkerId,
                Name = x.Worker.Name,
                Area = x.Worker.Area,
                ExperienceYears = x.Worker.ExperienceYears,
                AvgRating = x.Worker.AvgRating,
                DistanceKm = Math.Round(x.Distance, 1),
                SkillIds = x.Worker.Skills.Select(s => s.SkillId).ToList()
            })
            .ToList();

        return Ok(result);
    }
}