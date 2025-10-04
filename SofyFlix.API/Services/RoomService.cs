using Microsoft.EntityFrameworkCore;
using SofyFlix.API.Services.Interfaces;
using SofyFlix.Data.Context;
using SofyFlix.Data.Models;
using SofyFlix.Domain.DTOs.Chat;
using SofyFlix.Domain.DTOs.Room;
using SofyFlix.Domain.DTOs.Response;
using SofyFlix.Domain.DTOs.WebSocket;
using SofyFlix.Domain.Models;

namespace SofyFlix.API.Services;

public class RoomService : IRoomService
{
    private readonly ILogger<RoomService> _logger;
    private readonly RoomDbContext _context;

    public RoomService(ILogger<RoomService> logger, RoomDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<RoomResponseDTO> CreateRoomAsync(CreateRoomRequestDTO request, string ownerId)
    {
        var room = new Room
        {
            Id = Guid.NewGuid().ToString(),
            Name = request.Name,
            OwnerId = ownerId,
            MaxParticipants = request.MaxParticipants,
            IsPrivate = request.IsPrivate,
            Password = request.Password,
            CreatedAt = DateTime.UtcNow,
            LastUpdatedAt = DateTime.UtcNow
        };

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Room created: {room.Id} by user {ownerId}");

        return MapToRoomResponseDTO(room);
    }

    public async Task<TypedResult<RoomResponseDTO>> JoinRoomAsync(string roomId, string userId, string username, string? password = null)
    {
        var room = await _context.Rooms
            .Include(r => r.Participants)
            .FirstOrDefaultAsync(r => r.Id == roomId);

        if (room == null)
        {
            return TypedResult<RoomResponseDTO>.Error("Room not found", 404);
        }

        if (room.IsPrivate && room.Password != password)
        {
            return TypedResult<RoomResponseDTO>.Error("Invalid password", 401);
        }

        // Check if user is already in room
        var existingParticipant = room.Participants.FirstOrDefault(p => p.UserId == userId);
        if (existingParticipant != null)
        {
            existingParticipant.IsConnected = true;
            existingParticipant.LastSeenAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
        else
        {
            // Check room capacity
            var activeParticipants = room.Participants.Count(p => p.IsConnected);
            if (activeParticipants >= room.MaxParticipants)
            {
                return TypedResult<RoomResponseDTO>.Error("Room is full", 400);
            }

            var participant = new RoomParticipant
            {
                RoomId = roomId,
                UserId = userId,
                Username = username,
                JoinedAt = DateTime.UtcNow,
                IsConnected = true,
                LastSeenAt = DateTime.UtcNow
            };

            _context.RoomParticipants.Add(participant);
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation($"User {userId} joined room {roomId}");

        return TypedResult<RoomResponseDTO>.Success(MapToRoomResponseDTO(room));
    }

    public async Task LeaveRoomAsync(string roomId, string userId)
    {
        var participant = await _context.RoomParticipants
            .FirstOrDefaultAsync(p => p.RoomId == roomId && p.UserId == userId);
        
        if (participant != null)
        {
            participant.IsConnected = false;
            participant.LastSeenAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            _logger.LogInformation($"User {userId} left room {roomId}");
        }

        await Task.CompletedTask;
    }

    public async Task<RoomResponseDTO?> GetRoomAsync(string roomId)
    {
        var room = await _context.Rooms
            .Include(r => r.Participants)
            .FirstOrDefaultAsync(r => r.Id == roomId);

        if (room != null)
        {
            return MapToRoomResponseDTO(room);
        }

        return null;
    }

    public async Task<List<RoomListItemDTO>> GetRoomsAsync(int page = 1, int pageSize = 10)
    {
        var rooms = await _context.Rooms
            .Include(r => r.Participants)
            .Where(r => !r.IsPrivate) // Only show public rooms
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(room => new RoomListItemDTO
            {
                Id = room.Id,
                Name = room.Name,
                CurrentParticipants = room.Participants.Count(p => p.IsConnected),
                MaxParticipants = room.MaxParticipants,
                IsPrivate = room.IsPrivate,
                CreatedAt = room.CreatedAt,
                CurrentVideoTitle = room.CurrentVideoTitle
            })
            .ToListAsync();

        return rooms;
    }

    public async Task<TypedResult<bool>> DeleteRoomAsync(string roomId, string userId)
    {
        var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == roomId);
        
        if (room == null)
        {
            return TypedResult<bool>.Error("Room not found", 404);
        }

        if (room.OwnerId != userId)
        {
            return TypedResult<bool>.Error("Only room owner can delete the room", 403);
        }

        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Room {roomId} deleted by owner {userId}");

        return TypedResult<bool>.Success(true);
    }

    public async Task<TypedResult<RoomResponseDTO>> UpdateRoomVideoAsync(string roomId, string userId, string videoId, string videoTitle, string videoUrl)
    {
        var room = await _context.Rooms
            .Include(r => r.Participants)
            .FirstOrDefaultAsync(r => r.Id == roomId);

        if (room == null)
        {
            return TypedResult<RoomResponseDTO>.Error("Room not found", 404);
        }

        if (room.OwnerId != userId)
        {
            return TypedResult<RoomResponseDTO>.Error("Only room owner can change the video", 403);
        }

        room.CurrentVideoId = videoId;
        room.CurrentVideoTitle = videoTitle;
        room.CurrentVideoUrl = videoUrl;
        room.CurrentVideoTime = 0;
        room.IsPlaying = false;
        room.LastUpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation($"Room {roomId} video updated to {videoId} by owner {userId}");

        return TypedResult<RoomResponseDTO>.Success(MapToRoomResponseDTO(room));
    }

    public async Task<bool> IsUserInRoomAsync(string roomId, string userId)
    {
        return await _context.RoomParticipants
            .AnyAsync(p => p.RoomId == roomId && p.UserId == userId && p.IsConnected);
    }

    public async Task<bool> IsUserRoomOwnerAsync(string roomId, string userId)
    {
        var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == roomId);
        return room?.OwnerId == userId;
    }

    private RoomResponseDTO MapToRoomResponseDTO(Room room)
    {
        var participants = room.Participants?.Where(p => p.IsConnected).ToList() 
            ?? new List<RoomParticipant>();

        return new RoomResponseDTO
        {
            Id = room.Id,
            Name = room.Name,
            OwnerId = room.OwnerId,
            CurrentVideoId = room.CurrentVideoId,
            CurrentVideoTitle = room.CurrentVideoTitle,
            CurrentVideoUrl = room.CurrentVideoUrl,
            CurrentVideoTime = room.CurrentVideoTime,
            IsPlaying = room.IsPlaying,
            CreatedAt = room.CreatedAt,
            MaxParticipants = room.MaxParticipants,
            CurrentParticipants = participants.Count,
            IsPrivate = room.IsPrivate,
            Participants = participants.Select(p => new RoomParticipantDTO
            {
                UserId = p.UserId,
                Username = p.Username,
                JoinedAt = p.JoinedAt,
                IsConnected = p.IsConnected,
                IsOwner = p.UserId == room.OwnerId
            }).ToList()
        };
    }

    // Chat methods
    public async Task<ChatMessageDTO> SaveChatMessageAsync(string roomId, string userId, string username, string message, bool isSystemMessage = false)
    {
        var chatMessage = new Domain.Models.ChatMessage
        {
            RoomId = roomId,
            UserId = userId,
            Username = username,
            Message = message,
            SentAt = DateTime.UtcNow,
            IsSystemMessage = isSystemMessage
        };

        _context.ChatMessages.Add(chatMessage);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Chat message saved: Room {roomId}, User {username}: {message}");

        return new ChatMessageDTO
        {
            Id = chatMessage.Id,
            RoomId = chatMessage.RoomId,
            UserId = chatMessage.UserId,
            Username = chatMessage.Username,
            Message = chatMessage.Message,
            SentAt = chatMessage.SentAt,
            IsSystemMessage = chatMessage.IsSystemMessage
        };
    }

    public async Task<List<ChatMessageDTO>> GetChatMessagesAsync(string roomId, int limit = 50)
    {
        var messages = await _context.ChatMessages
            .Where(m => m.RoomId == roomId)
            .OrderByDescending(m => m.SentAt)
            .Take(limit)
            .OrderBy(m => m.SentAt)
            .Select(m => new ChatMessageDTO
            {
                Id = m.Id,
                RoomId = m.RoomId,
                UserId = m.UserId,
                Username = m.Username,
                Message = m.Message,
                SentAt = m.SentAt,
                IsSystemMessage = m.IsSystemMessage
            })
            .ToListAsync();

        return messages;
    }

    // Video synchronization methods
    public async Task<VideoStateDTO?> GetVideoStateAsync(string roomId)
    {
        var videoState = await _context.VideoStates
            .FirstOrDefaultAsync(vs => vs.RoomId == roomId);

        if (videoState == null)
            return null;

        return new VideoStateDTO
        {
            RoomId = videoState.RoomId,
            VideoId = videoState.VideoId,
            VideoTitle = videoState.VideoTitle,
            IsPlaying = videoState.IsPlaying,
            CurrentTime = videoState.CurrentTime,
            Duration = videoState.Duration,
            PlaybackRate = videoState.PlaybackRate,
            LastUpdated = videoState.LastUpdated,
            LastUpdatedBy = videoState.LastUpdatedBy,
            LastUpdatedByUsername = videoState.LastUpdatedByUsername
        };
    }

    public async Task<TypedResult<VideoStateDTO>> UpdateVideoStateAsync(string roomId, string userId, VideoControlMessageDTO controlMessage)
    {
        try
        {
            // Check if user is in the room
            var isUserInRoom = await IsUserInRoomAsync(roomId, userId);
            if (!isUserInRoom)
            {
                return TypedResult<VideoStateDTO>.Error("User is not a member of this room");
            }

            // Get or create video state
            var videoState = await _context.VideoStates
                .FirstOrDefaultAsync(vs => vs.RoomId == roomId);

            if (videoState == null)
            {
                videoState = new VideoState
                {
                    RoomId = roomId,
                    VideoId = controlMessage.VideoId,
                    VideoTitle = string.Empty,
                    IsPlaying = false,
                    CurrentTime = 0,
                    Duration = 0,
                    PlaybackRate = 1.0,
                    LastUpdated = DateTime.UtcNow,
                    LastUpdatedBy = userId,
                    LastUpdatedByUsername = controlMessage.Username
                };
                _context.VideoStates.Add(videoState);
            }

            // Update video state based on control message type
            switch (controlMessage.Type.ToLower())
            {
                case "play":
                    videoState.IsPlaying = true;
                    videoState.CurrentTime = controlMessage.CurrentTime;
                    break;
                case "pause":
                    videoState.IsPlaying = false;
                    videoState.CurrentTime = controlMessage.CurrentTime;
                    break;
                case "seek":
                    videoState.CurrentTime = controlMessage.CurrentTime;
                    break;
                case "change":
                    videoState.VideoId = controlMessage.VideoId;
                    videoState.CurrentTime = 0;
                    videoState.IsPlaying = false;
                    break;
            }

            videoState.PlaybackRate = controlMessage.PlaybackRate;
            videoState.LastUpdated = DateTime.UtcNow;
            videoState.LastUpdatedBy = userId;
            videoState.LastUpdatedByUsername = controlMessage.Username;

            await _context.SaveChangesAsync();

            var result = new VideoStateDTO
            {
                RoomId = videoState.RoomId,
                VideoId = videoState.VideoId,
                VideoTitle = videoState.VideoTitle,
                IsPlaying = videoState.IsPlaying,
                CurrentTime = videoState.CurrentTime,
                Duration = videoState.Duration,
                PlaybackRate = videoState.PlaybackRate,
                LastUpdated = videoState.LastUpdated,
                LastUpdatedBy = videoState.LastUpdatedBy,
                LastUpdatedByUsername = videoState.LastUpdatedByUsername
            };

            _logger.LogInformation($"Video state updated for room {roomId} by user {userId}: {controlMessage.Type}");
            return TypedResult<VideoStateDTO>.Success(result);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error updating video state for room {roomId}: {ex.Message}");
            return TypedResult<VideoStateDTO>.Error("Failed to update video state");
        }
    }

    public async Task<TypedResult<VideoStateDTO>> ChangeVideoAsync(string roomId, string userId, string videoId, string videoTitle)
    {
        try
        {
            // Check if user is room owner (only owner can change video)
            var isOwner = await IsUserRoomOwnerAsync(roomId, userId);
            if (!isOwner)
            {
                return TypedResult<VideoStateDTO>.Error("Only room owner can change the video");
            }

            // Get username
            var participant = await _context.RoomParticipants
                .FirstOrDefaultAsync(p => p.RoomId == roomId && p.UserId == userId);
            
            var username = participant?.Username ?? "Unknown";

            // Get or create video state
            var videoState = await _context.VideoStates
                .FirstOrDefaultAsync(vs => vs.RoomId == roomId);

            if (videoState == null)
            {
                videoState = new VideoState
                {
                    RoomId = roomId
                };
                _context.VideoStates.Add(videoState);
            }

            // Update video information
            videoState.VideoId = videoId;
            videoState.VideoTitle = videoTitle;
            videoState.CurrentTime = 0;
            videoState.IsPlaying = false;
            videoState.PlaybackRate = 1.0;
            videoState.LastUpdated = DateTime.UtcNow;
            videoState.LastUpdatedBy = userId;
            videoState.LastUpdatedByUsername = username;

            await _context.SaveChangesAsync();

            var result = new VideoStateDTO
            {
                RoomId = videoState.RoomId,
                VideoId = videoState.VideoId,
                VideoTitle = videoState.VideoTitle,
                IsPlaying = videoState.IsPlaying,
                CurrentTime = videoState.CurrentTime,
                Duration = videoState.Duration,
                PlaybackRate = videoState.PlaybackRate,
                LastUpdated = videoState.LastUpdated,
                LastUpdatedBy = videoState.LastUpdatedBy,
                LastUpdatedByUsername = videoState.LastUpdatedByUsername
            };

            _logger.LogInformation($"Video changed for room {roomId} by owner {userId}: {videoTitle}");
            return TypedResult<VideoStateDTO>.Success(result);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error changing video for room {roomId}: {ex.Message}");
            return TypedResult<VideoStateDTO>.Error("Failed to change video");
        }
    }

    public async Task<VideoStateDTO> InitializeVideoStateAsync(string roomId)
    {
        var videoState = new VideoState
        {
            RoomId = roomId,
            VideoId = null,
            VideoTitle = string.Empty,
            IsPlaying = false,
            CurrentTime = 0,
            Duration = 0,
            PlaybackRate = 1.0,
            LastUpdated = DateTime.UtcNow,
            LastUpdatedBy = string.Empty,
            LastUpdatedByUsername = string.Empty
        };

        _context.VideoStates.Add(videoState);
        await _context.SaveChangesAsync();

        return new VideoStateDTO
        {
            RoomId = videoState.RoomId,
            VideoId = videoState.VideoId,
            VideoTitle = videoState.VideoTitle,
            IsPlaying = videoState.IsPlaying,
            CurrentTime = videoState.CurrentTime,
            Duration = videoState.Duration,
            PlaybackRate = videoState.PlaybackRate,
            LastUpdated = videoState.LastUpdated,
            LastUpdatedBy = videoState.LastUpdatedBy,
            LastUpdatedByUsername = videoState.LastUpdatedByUsername
        };
    }
}   
