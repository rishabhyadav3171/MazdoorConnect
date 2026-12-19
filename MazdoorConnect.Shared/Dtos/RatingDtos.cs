using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MazdoorConnect.Shared.Dtos;

// "Ye rating dena baaki hai" ki list ka ek item
public class RatingTaskDto
{
    public int JobId { get; set; }
    public int ToUserId { get; set; }
    public string ToName { get; set; } = string.Empty;
    public string ToRole { get; set; } = string.Empty;
    public string SkillNameHindi { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
}

public class CreateRatingRequest
{
    public int JobId { get; set; }
    public int ToUserId { get; set; }
    public int Stars { get; set; }
    public string Comment { get; set; } = string.Empty;
}

// Mujhe mili hui ek rating
public class ReceivedRatingDto
{
    public int Stars { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string SkillNameHindi { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class MyRatingsDto
{
    public decimal AverageStars { get; set; }
    public int Count { get; set; }
    public List<ReceivedRatingDto> Items { get; set; } = new();
}