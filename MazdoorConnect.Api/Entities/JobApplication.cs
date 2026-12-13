using MazdoorConnect.Shared.Constants;

namespace MazdoorConnect.Api.Entities;

public class JobApplication
{
    public int ApplicationId { get; set; }
    public int JobId { get; set; }
    public int WorkerId { get; set; }
    public string Status { get; set; } = ApplicationStatus.Applied;
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

    public Job Job { get; set; } = null!;
    public WorkerProfile Worker { get; set; } = null!;
}