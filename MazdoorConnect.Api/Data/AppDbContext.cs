using MazdoorConnect.Api.Entities;
using Microsoft.EntityFrameworkCore;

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
    public DbSet<WorkerProfile> WorkerProfiles => Set<WorkerProfile>();
    public DbSet<WorkerSkill> WorkerSkills => Set<WorkerSkill>();
    public DbSet<BuilderProfile> BuilderProfiles => Set<BuilderProfile>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<Rating> Ratings => Set<Rating>();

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

        modelBuilder.Entity<WorkerProfile>(entity =>
        {
            entity.HasKey(w => w.WorkerId);
            entity.Property(w => w.Name).IsRequired().HasMaxLength(60);
            entity.Property(w => w.Area).HasMaxLength(100);
            entity.Property(w => w.PhotoUrl).HasMaxLength(300);
            entity.Property(w => w.AvgRating).HasPrecision(3, 2);
            entity.HasIndex(w => w.UserId).IsUnique();

            entity.HasOne<User>().WithOne().HasForeignKey<WorkerProfile>(w => w.UserId);
            entity.HasMany(w => w.Skills).WithOne().HasForeignKey(ws => ws.WorkerId);
        });

        modelBuilder.Entity<WorkerSkill>(entity =>
        {
            entity.HasKey(ws => new { ws.WorkerId, ws.SkillId });

            entity.HasOne<Skill>()
                  .WithMany()
                  .HasForeignKey(ws => ws.SkillId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BuilderProfile>(entity =>
        {
            entity.HasKey(b => b.BuilderId);
            entity.Property(b => b.Name).IsRequired().HasMaxLength(60);
            entity.Property(b => b.CompanyName).HasMaxLength(100);
            entity.Property(b => b.City).HasMaxLength(60);
            entity.Property(b => b.AvgRating).HasPrecision(3, 2);
            entity.HasIndex(b => b.UserId).IsUnique();

            entity.HasOne<User>().WithOne().HasForeignKey<BuilderProfile>(b => b.UserId);
        });

        modelBuilder.Entity<Job>(entity =>
        {
            entity.HasKey(j => j.JobId);
            entity.Property(j => j.DailyWage).HasPrecision(10, 2);
            entity.Property(j => j.StartDate).HasColumnType("date");
            entity.Property(j => j.Address).HasMaxLength(200);
            entity.Property(j => j.Status).IsRequired().HasMaxLength(20);

            entity.HasOne(j => j.Builder).WithMany().HasForeignKey(j => j.BuilderId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(j => j.Skill).WithMany().HasForeignKey(j => j.SkillId)
                  .OnDelete(DeleteBehavior.Restrict);

            // "Khule kaam, aane wali tareekh" wali query tez rahe
            entity.HasIndex(j => new { j.Status, j.StartDate });
        });

        modelBuilder.Entity<JobApplication>(entity =>
        {
            entity.HasKey(a => a.ApplicationId);
            entity.Property(a => a.Status).IsRequired().HasMaxLength(20);

            // Ek mazdoor ek kaam par ek hi baar aavedan kar sakta hai
            entity.HasIndex(a => new { a.JobId, a.WorkerId }).IsUnique();

            entity.HasOne(a => a.Job).WithMany().HasForeignKey(a => a.JobId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Worker).WithMany().HasForeignKey(a => a.WorkerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Rating>(entity =>
        {
            entity.HasKey(r => r.RatingId);
            entity.Property(r => r.Comment).HasMaxLength(200);

            // Ek kaam par ek insaan ko ek hi baar rating
            entity.HasIndex(r => new { r.JobId, r.FromUserId, r.ToUserId }).IsUnique();
            entity.HasIndex(r => r.ToUserId);

            // Database khud bhi 1 se 5 se bahar ke tare rokega
            entity.ToTable(t => t.HasCheckConstraint("CK_Ratings_Stars", "[Stars] >= 1 AND [Stars] <= 5"));

            entity.HasOne<Job>().WithMany().HasForeignKey(r => r.JobId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(r => r.FromUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(r => r.ToUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}