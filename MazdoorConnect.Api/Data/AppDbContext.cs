using MazdoorConnect.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace MazdoorConnect.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<User> Users => Set<User>();
    public DbSet<OtpRequest> OtpRequests => Set<OtpRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Skill>(entity =>
        {
            entity.HasKey(s => s.SkillId);
            entity.Property(s => s.NameHindi).IsRequired().HasMaxLength(50);
            entity.Property(s => s.NameEnglish).IsRequired().HasMaxLength(50);
            entity.Property(s => s.IconName).HasMaxLength(50);

            entity.HasData(
                new Skill { SkillId = 1, NameHindi = "मिस्त्री", NameEnglish = "Mason", IconName = "Construction" },
                new Skill { SkillId = 2, NameHindi = "पेंटर", NameEnglish = "Painter", IconName = "FormatPaint" },
                new Skill { SkillId = 3, NameHindi = "बिजली वाले", NameEnglish = "Electrician", IconName = "ElectricalServices" },
                new Skill { SkillId = 4, NameHindi = "प्लंबर", NameEnglish = "Plumber", IconName = "Plumbing" },
                new Skill { SkillId = 5, NameHindi = "हेल्पर", NameEnglish = "Helper", IconName = "Engineering" },
                new Skill { SkillId = 6, NameHindi = "टाइल वाले", NameEnglish = "Tiler", IconName = "GridView" },
                new Skill { SkillId = 7, NameHindi = "कारपेंटर", NameEnglish = "Carpenter", IconName = "Handyman" }
            );
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.UserId);
            entity.Property(u => u.MobileNumber).IsRequired().HasMaxLength(15);
            entity.Property(u => u.Role).IsRequired().HasMaxLength(20);
            entity.HasIndex(u => u.MobileNumber).IsUnique();
        });

        modelBuilder.Entity<OtpRequest>(entity =>
        {
            entity.HasKey(o => o.OtpId);
            entity.Property(o => o.MobileNumber).IsRequired().HasMaxLength(15);
            entity.Property(o => o.OtpHash).IsRequired().HasMaxLength(100);
            entity.HasIndex(o => o.MobileNumber);
        });
    }
}