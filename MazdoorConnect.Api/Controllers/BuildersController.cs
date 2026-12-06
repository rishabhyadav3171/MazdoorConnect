using MazdoorConnect.Api.Data;
using MazdoorConnect.Api.Entities;
using MazdoorConnect.Shared.Constants;
using MazdoorConnect.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MazdoorConnect.Api.Controllers;

[ApiController]
[Route("api/builders")]
[Authorize(Roles = Roles.Builder)]
public class BuildersController : ControllerBase
{
    private readonly AppDbContext _db;

    public BuildersController(AppDbContext db)
    {
        _db = db;
    }

    private int CurrentUserId => int.Parse(User.FindFirst("sub")!.Value);

    [HttpGet("profile")]
    public async Task<ActionResult<BuilderProfileDto>> GetProfile()
    {
        var profile = await _db.BuilderProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.UserId == CurrentUserId);

        if (profile is null)
            return NotFound(new ApiError { Message = "प्रोफ़ाइल अभी बनी नहीं है।" });

        return Ok(ToDto(profile));
    }

    [HttpPut("profile")]
    public async Task<ActionResult<BuilderProfileDto>> SaveProfile(SaveBuilderProfileRequest request)
    {
        var name = request.Name.Trim();
        var company = request.CompanyName.Trim();
        var city = request.City.Trim();

        if (name.Length < 2 || name.Length > 60)
            return BadRequest(new ApiError { Message = "नाम 2 से 60 अक्षर का होना चाहिए।" });

        if (company.Length > 100)
            return BadRequest(new ApiError { Message = "कंपनी का नाम बहुत लंबा है।" });

        if (city.Length < 2 || city.Length > 60)
            return BadRequest(new ApiError { Message = "अपना शहर लिखें।" });

        var profile = await _db.BuilderProfiles.FirstOrDefaultAsync(b => b.UserId == CurrentUserId);

        if (profile is null)
        {
            profile = new BuilderProfile { UserId = CurrentUserId };
            _db.BuilderProfiles.Add(profile);
        }

        profile.Name = name;
        profile.CompanyName = company;
        profile.City = city;

        await _db.SaveChangesAsync();

        return Ok(ToDto(profile));
    }

    private static BuilderProfileDto ToDto(BuilderProfile b) => new()
    {
        BuilderId = b.BuilderId,
        Name = b.Name,
        CompanyName = b.CompanyName,
        City = b.City
    };
}