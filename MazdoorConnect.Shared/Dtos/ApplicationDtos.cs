using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MazdoorConnect.Shared.Dtos;

public class SelectWorkerRequest
{
    public int ApplicationId { get; set; }
}

// Builder ko dikhne wala aavedan karne wala mazdoor
public class ApplicantDto
{
    public int ApplicationId { get; set; }
    public int WorkerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public decimal AvgRating { get; set; }
    public List<int> SkillIds { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public DateTime AppliedAt { get; set; }

    // Sirf tab bharta hai jab builder is mazdoor ko chun le
    public string? MobileNumber { get; set; }
}

// Mazdoor ko dikhne wala apna aavedan
public class MyApplicationDto
{
    public int ApplicationId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime AppliedAt { get; set; }
    public JobDto Job { get; set; } = new();

    // Sirf tab bharta hai jab mazdoor chuna gaya ho
    public string? BuilderMobile { get; set; }
}