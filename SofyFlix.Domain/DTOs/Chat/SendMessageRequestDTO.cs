namespace SofyFlix.Domain.DTOs.Chat;

public class SendMessageRequestDTO
{
    public string RoomId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
