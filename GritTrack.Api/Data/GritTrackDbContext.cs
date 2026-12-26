using GritTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GritTrack.Api.Data;

/// <summary>The EF Core door into SQL Server. Only the SQL repository uses it.</summary>
public class GritTrackDbContext : DbContext
{
    /// <summary>Takes the connection settings that Program.cs (or the design-time factory) sets up.</summary>
    public GritTrackDbContext(DbContextOptions<GritTrackDbContext> options) : base(options)
    {
    }

    /// <summary>The Courses table.</summary>
    public DbSet<Course> Courses => Set<Course>();

    /// <summary>The Accounts table.</summary>
    public DbSet<Account> Accounts => Set<Account>();

    /// <summary>Sets up both tables: the keys, the column size limits, and what has to be unique.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(builder =>
        {
            builder.HasKey(account => account.Id);
            builder.Property(account => account.Id).ValueGeneratedNever();
            builder.Property(account => account.Email).IsRequired().HasMaxLength(254);
            builder.Property(account => account.PasswordHash).IsRequired().HasMaxLength(256);

            // one account per email
            builder.HasIndex(account => account.Email).IsUnique();
        });

        modelBuilder.Entity<Course>(builder =>
        {
            builder.HasKey(course => course.Id);

            // limits match the request rules, so the database never accepts what the API would refuse
            builder.Property(course => course.Name).IsRequired().HasMaxLength(100);
            builder.Property(course => course.CourseCode).IsRequired().HasMaxLength(10);
            builder.Property(course => course.Instructor).HasMaxLength(100);
            builder.Property(course => course.CurrentGrade).IsRequired().HasMaxLength(2);

            // a course can only belong to a real account
            builder.HasOne<Account>().WithMany().HasForeignKey(course => course.OwnerId).OnDelete(DeleteBehavior.Restrict);

            // one person can't have the same code twice, but two people can both take CS201.
            // no filter, or EF would skip this rule for the courses that belong to nobody
            builder.HasIndex(course => new { course.OwnerId, course.CourseCode }).IsUnique().HasFilter(null);
        });
    }
}
