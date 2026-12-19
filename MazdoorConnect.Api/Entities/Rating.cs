namespace MazdoorConnect.Api.Entities;

public class Rating
{
    public int RatingId { get; set; }
    public int JobId { get; set; }
    public int FromUserId { get; set; }
    public int ToUserId { get; set; }
    public int Stars { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}