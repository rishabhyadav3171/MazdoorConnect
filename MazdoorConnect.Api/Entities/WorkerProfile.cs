namespace MazdoorConnect.Api.Entities;

public class WorkerProfile
{
    public int WorkerId { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int ExperienceYears { get; set; }
    public bool IsAvailableToday { get; set; }
    public DateTime? AvailabilityUpdatedAt { get; set; }
    public decimal AvgRating { get; set; }

    public List<WorkerSkill> Skills { get; set; } = new();
}