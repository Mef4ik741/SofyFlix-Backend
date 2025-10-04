using System.ComponentModel.DataAnnotations;

namespace SofyFlix.Domain.Models;

public class Room
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [Required]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    public string OwnerId { get; set; } = string.Empty;
    
    public string? CurrentVideoId { get; set; }
    
    public string? CurrentVideoTitle { get; set; }
    
    public string? CurrentVideoUrl { get; set; }
    
    public double CurrentVideoTime { get; set; } = 0;
    
    public bool IsPlaying { get; set; } = false;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
    
    public int MaxParticipants { get; set; } = 10;
    
    public bool IsPrivate { get; set; } = false;
    
    public string? Password { get; set; }
    
    // Navigation properties
    public virtual ICollection<RoomParticipant> Participants { get; set; } = new List<RoomParticipant>();
}
