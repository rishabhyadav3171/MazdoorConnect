using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MazdoorConnect.Shared.Dtos;

public class CreateJobRequest
{
    public int SkillId { get; set; }
    public int WorkersNeeded { get; set; }
    public DateTime StartDate { get; set; }
    public int Days { get; set; }
    public decimal DailyWage { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Address { get; set; } = string.Empty;
}

public class JobDto
{
    public int JobId { get; set; }
    public int SkillId { get; set; }
    public string SkillNameHindi { get; set; } = string.Empty;
    public string SkillIconName { get; set; } = string.Empty;
    public int WorkersNeeded { get; set; }
    public DateTime StartDate { get; set; }
    public int Days { get; set; }
    public decimal DailyWage { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Address { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string BuilderName { get; set; } = string.Empty;
    public decimal BuilderRating { get; set; }

    // Builder ki list me dikhane ke liye
    public int ApplicantCount { get; set; }
    public int SelectedCount { get; set; }
}

// Mazdoor ko dikhne wala kaam: JobDto + doori + kya usne pehle hi aavedan kiya
public class NearbyJobDto : JobDto
{
    public double DistanceKm { get; set; }
    public bool HasApplied { get; set; }
}

// Builder ko dikhne wala mazdoor. Mobile number jaan-boojhkar nahi hai.
public class NearbyWorkerDto
{
    public int WorkerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public decimal AvgRating { get; set; }
    public double DistanceKm { get; set; }
    public List<int> SkillIds { get; set; } = new();
}