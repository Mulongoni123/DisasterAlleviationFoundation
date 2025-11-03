using System.Collections.Generic;
using System.Reflection;
using DisasterAlleviationFoundation.Models;
using Microsoft.EntityFrameworkCore;

namespace DisasterAlleviationFoundation.Data;
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    // User and Authentication
    public DbSet<User> Users { get; set; }

   

    // Volunteer Management
    public DbSet<Volunteer> Volunteers { get; set; }
    public DbSet<VolunteerAssignment> VolunteerAssignments { get; set; }

    // Disaster Management
    public DbSet<Disaster> Disasters { get; set; }

    // Donation Management
    public DbSet<Donation> Donations { get; set; }

    // Resource Management
    public DbSet<Resource> Resources { get; set; }
    public DbSet<ResourceAllocation> ResourceAllocations { get; set; }

    // Location Management
    public DbSet<Location> Locations { get; set; }

    // Notifications and Media
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<MediaUpload> MediaUploads { get; set; }

    // Audit Logs
    public DbSet<AuditLog> AuditLogs { get; set; }

    public DbSet<VolunteerTask> VolunteerTasks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Donation>(entity =>
        {
            entity.Property(d => d.PaymentReference)
                  .HasMaxLength(200)
                  .IsRequired(false); // Make it nullable in database
        });

        // Configure decimal precision for Location
        modelBuilder.Entity<Location>()
            .Property(l => l.Latitude)
            .HasPrecision(9, 6);

        modelBuilder.Entity<Location>()
            .Property(l => l.Longitude)
            .HasPrecision(9, 6);

        // Configure decimal precision for Donation
        modelBuilder.Entity<Donation>()
            .Property(d => d.Amount)
            .HasPrecision(18, 2);

        // Configure relationships
        modelBuilder.Entity<Volunteer>()
            .HasOne(v => v.User)
            .WithMany()
            .HasForeignKey(v => v.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<VolunteerAssignment>()
            .HasOne(va => va.Volunteer)
            .WithMany(v => v.Assignments)
            .HasForeignKey(va => va.VolunteerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<VolunteerAssignment>()
            .HasOne(va => va.Disaster)
            .WithMany(d => d.VolunteerAssignments)
            .HasForeignKey(va => va.DisasterId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Donation>()
            .HasOne(d => d.User)
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Donation>()
            .HasOne(d => d.Disaster)
            .WithMany()
            .HasForeignKey(d => d.DisasterId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Disaster>()
            .HasOne(d => d.ReportedBy)
            .WithMany()
            .HasForeignKey(d => d.ReportedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Add indexes for performance
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Donation>()
            .HasIndex(d => d.DonatedAt);

        modelBuilder.Entity<Disaster>()
            .HasIndex(d => d.ReportedAt);

        modelBuilder.Entity<VolunteerAssignment>()
            .HasIndex(va => va.Status);

        modelBuilder.Entity<Notification>()
            .HasIndex(n => n.SentAt);
    }
}