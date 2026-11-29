using MazdoorConnect.Api.Data;
using MazdoorConnect.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MazdoorConnect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SkillsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SkillsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<SkillDto>>> GetAll()
    {
        var skills = await _db.Skills
            .AsNoTracking()
            .OrderBy(s => s.SkillId)
            .Select(s => new SkillDto
            {
                SkillId = s.SkillId,
                NameHindi = s.NameHindi,
                NameEnglish = s.NameEnglish,
                IconName = s.IconName
            })
            .ToListAsync();

        return Ok(skills);
    }
}