using MazdoorConnect.Shared.Constants;

namespace MazdoorConnect.Api.Entities;

public class Job
{
    public int JobId { get; set; }
    public int BuilderId { get; set; }
    public int SkillId { get; set; }
    public int WorkersNeeded { get; set; }
    public DateTime StartDate { get; set; }
    public int Days { get; set; }
    public decimal DailyWage { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Address { get; set; } = string.Empty;
    public string Status { get; set; } = JobStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public BuilderProfile Builder { get; set; } = null!;
    public Skill Skill { get; set; } = null!;
}