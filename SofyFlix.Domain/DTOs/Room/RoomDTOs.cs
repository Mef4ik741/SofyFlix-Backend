namespace SofyFlix.Domain.DTOs.Room;

public class CreateRoomRequestDTO
{
    public string Name { get; set; } = string.Empty;
    public int MaxParticipants { get; set; } = 10;
    public bool IsPrivate { get; set; } = false;
    public string? Password { get; set; }
}

public class JoinRoomRequestDTO
{
    public string RoomId { get; set; } = string.Empty;
    public string? Password { get; set; }
}

public class RoomResponseDTO
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string? CurrentVideoId { get; set; }
    public string? CurrentVideoTitle { get; set; }
    public string? CurrentVideoUrl { get; set; }
    public double CurrentVideoTime { get; set; }
    public bool IsPlaying { get; set; }
    public DateTime CreatedAt { get; set; }
    public int MaxParticipants { get; set; }
    public int CurrentParticipants { get; set; }
    public bool IsPrivate { get; set; }
    public List<RoomParticipantDTO> Participants { get; set; } = new();
}

public class RoomParticipantDTO
{
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
    public bool IsConnected { get; set; }
    public bool IsOwner { get; set; }
}

public class RoomListItemDTO
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CurrentParticipants { get; set; }
    public int MaxParticipants { get; set; }
    public bool IsPrivate { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CurrentVideoTitle { get; set; }
}
