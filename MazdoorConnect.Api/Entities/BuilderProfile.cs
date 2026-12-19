namespace MazdoorConnect.Api.Entities;

public class BuilderProfile
{
    public int BuilderId { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal AvgRating { get; set; }
}