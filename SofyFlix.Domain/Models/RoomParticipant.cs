using System.ComponentModel.DataAnnotations;

namespace SofyFlix.Domain.Models;

public class RoomParticipant
{
    [Key]
    public int Id { get; set; }
    
    [Required]
    public string RoomId { get; set; } = string.Empty;
    
    [Required]
    public string UserId { get; set; } = string.Empty;
    
    [Required]
    public string Username { get; set; } = string.Empty;
    
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    
    public bool IsConnected { get; set; } = true;
    
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
    
    public string? ConnectionId { get; set; }
    
    // Navigation properties
    public virtual Room Room { get; set; } = null!;
}
