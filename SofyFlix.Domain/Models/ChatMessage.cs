namespace SofyFlix.Domain.Models;

public class ChatMessage
{
    public int Id { get; set; }
    public string RoomId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsSystemMessage { get; set; } = false;
    
    // Navigation property
    public Room? Room { get; set; }
}
