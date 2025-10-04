namespace SofyFlix.Domain.DTOs.WebSocket;

public class VideoStateDTO
{
    public string RoomId { get; set; } = string.Empty;
    public string? VideoId { get; set; } // Current YouTube video ID (null if no video)
    public string VideoTitle { get; set; } = string.Empty;
    public bool IsPlaying { get; set; } = false;
    public double CurrentTime { get; set; } = 0.0; // Current playback position in seconds
    public double Duration { get; set; } = 0.0; // Total video duration in seconds
    public double PlaybackRate { get; set; } = 1.0; // Playback speed
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    public string LastUpdatedBy { get; set; } = string.Empty; // UserId who made the last change
    public string LastUpdatedByUsername { get; set; } = string.Empty;
}
