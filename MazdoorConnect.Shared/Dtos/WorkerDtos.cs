using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace MazdoorConnect.Shared.Dtos;

public class WorkerProfileDto
{
    public int WorkerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int ExperienceYears { get; set; }
    public bool IsAvailableToday { get; set; }
    public decimal AvgRating { get; set; }
    public List<int> SkillIds { get; set; } = new();
}

public class SaveWorkerProfileRequest
{
    public string Name { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int ExperienceYears { get; set; }
    public List<int> SkillIds { get; set; } = new();
}

public class SetAvailabilityRequest
{
    public bool IsAvailable { get; set; }
}