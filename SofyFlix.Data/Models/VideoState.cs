using System.ComponentModel.DataAnnotations;
using SofyFlix.Domain.Models;

namespace SofyFlix.Data.Models;

public class VideoState
{
    [Key]
    public string RoomId { get; set; } = string.Empty; // Primary key - one video state per room
    
    public string? VideoId { get; set; } // YouTube video ID (nullable - room may have no video)
    
    [MaxLength(200)]
    public string VideoTitle { get; set; } = string.Empty;
    
    public bool IsPlaying { get; set; } = false;
    
    public double CurrentTime { get; set; } = 0.0; // Current playback position in seconds
    
    public double Duration { get; set; } = 0.0; // Total video duration in seconds
    
    public double PlaybackRate { get; set; } = 1.0; // Playback speed (1.0 = normal)
    
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    
    [MaxLength(450)]
    public string LastUpdatedBy { get; set; } = string.Empty; // UserId who made the last change
    
    [MaxLength(50)]
    public string LastUpdatedByUsername { get; set; } = string.Empty;
    
    // Navigation property
    public virtual Room Room { get; set; } = null!;
}
