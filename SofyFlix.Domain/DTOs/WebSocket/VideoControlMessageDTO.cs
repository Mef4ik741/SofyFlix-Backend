namespace SofyFlix.Domain.DTOs.WebSocket;

public class VideoControlMessageDTO
{
    public string Type { get; set; } = string.Empty; // "play", "pause", "seek", "change"
    public string VideoId { get; set; } = string.Empty; // YouTube video ID
    public double CurrentTime { get; set; } // Current playback position in seconds
    public string RoomId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public double PlaybackRate { get; set; } = 1.0; // Playback speed (1.0 = normal)
}
