namespace SofyFlix.Domain.DTOs.WebSocket;

public class WebSocketMessage
{
    public string Type { get; set; } = string.Empty;
    public string RoomId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public object? Data { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class VideoControlMessage
{
    public string Action { get; set; } = string.Empty; // play, pause, seek, load
    public string VideoId { get; set; } = string.Empty;
    public string VideoTitle { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
    public double CurrentTime { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class ChatMessage
{
    public string Username { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class RoomUpdateMessage
{
    public string Action { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public int ParticipantCount { get; set; }
    public List<string> Participants { get; set; } = new();
}
