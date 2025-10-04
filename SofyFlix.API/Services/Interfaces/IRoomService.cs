using SofyFlix.Domain.DTOs.Chat;
using SofyFlix.Domain.DTOs.Room;
using SofyFlix.Domain.DTOs.Response;
using SofyFlix.Domain.DTOs.WebSocket;

namespace SofyFlix.API.Services.Interfaces;

public interface IRoomService
{
    Task<RoomResponseDTO> CreateRoomAsync(CreateRoomRequestDTO request, string ownerId);
    Task<TypedResult<RoomResponseDTO>> JoinRoomAsync(string roomId, string userId, string username, string? password = null);
    Task LeaveRoomAsync(string roomId, string userId);
    Task<RoomResponseDTO?> GetRoomAsync(string roomId);
    Task<List<RoomListItemDTO>> GetRoomsAsync(int page = 1, int pageSize = 10);
    Task<TypedResult<bool>> DeleteRoomAsync(string roomId, string userId);
    Task<TypedResult<RoomResponseDTO>> UpdateRoomVideoAsync(string roomId, string userId, string videoId, string videoTitle, string videoUrl);
    Task<bool> IsUserInRoomAsync(string roomId, string userId);
    Task<bool> IsUserRoomOwnerAsync(string roomId, string userId);
    
    // Chat methods
    Task<ChatMessageDTO> SaveChatMessageAsync(string roomId, string userId, string username, string message, bool isSystemMessage = false);
    Task<List<ChatMessageDTO>> GetChatMessagesAsync(string roomId, int limit = 50);
    
    // Video synchronization methods
    Task<VideoStateDTO?> GetVideoStateAsync(string roomId);
    Task<TypedResult<VideoStateDTO>> UpdateVideoStateAsync(string roomId, string userId, VideoControlMessageDTO controlMessage);
    Task<TypedResult<VideoStateDTO>> ChangeVideoAsync(string roomId, string userId, string videoId, string videoTitle);
    Task<VideoStateDTO> InitializeVideoStateAsync(string roomId);
}
