using Microsoft.EntityFrameworkCore;
using SofyFlix.Data.Models;
using SofyFlix.Domain.Models;

namespace SofyFlix.Data.Context;

public class RoomDbContext : DbContext
{
    public DbSet<Room> Rooms { get; set; }
    public DbSet<RoomParticipant> RoomParticipants { get; set; }
    public DbSet<ChatMessage> ChatMessages { get; set; }
    public DbSet<VideoState> VideoStates { get; set; }
    
    public RoomDbContext(DbContextOptions<RoomDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Room entity
        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.OwnerId).IsRequired();
            entity.HasIndex(e => e.OwnerId);
            entity.HasIndex(e => e.CreatedAt);
        });

        // Configure RoomParticipant entity
        modelBuilder.Entity<RoomParticipant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RoomId).IsRequired();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Username).IsRequired().HasMaxLength(50);
            
            // Configure relationship
            entity.HasOne(e => e.Room)
                  .WithMany(r => r.Participants)
                  .HasForeignKey(e => e.RoomId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Create composite index for performance
            entity.HasIndex(e => new { e.RoomId, e.UserId });
            entity.HasIndex(e => e.UserId);
        });

        // Configure ChatMessage entity
        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RoomId).IsRequired();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Username).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Message).IsRequired().HasMaxLength(1000);
            
            // Configure relationship
            entity.HasOne(e => e.Room)
                  .WithMany()
                  .HasForeignKey(e => e.RoomId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Create indexes for performance
            entity.HasIndex(e => e.RoomId);
            entity.HasIndex(e => e.SentAt);
            entity.HasIndex(e => new { e.RoomId, e.SentAt });
        });

        // Configure VideoState entity
        modelBuilder.Entity<VideoState>(entity =>
        {
            entity.HasKey(e => e.RoomId);
            entity.Property(e => e.VideoTitle).HasMaxLength(200);
            entity.Property(e => e.LastUpdatedBy).HasMaxLength(450);
            entity.Property(e => e.LastUpdatedByUsername).HasMaxLength(50);
            
            // Configure relationship - one video state per room
            entity.HasOne(e => e.Room)
                  .WithOne()
                  .HasForeignKey<VideoState>(e => e.RoomId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Create indexes for performance
            entity.HasIndex(e => e.LastUpdated);
            entity.HasIndex(e => e.VideoId);
        });
    }
    
}