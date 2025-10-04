using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SofyFlix.API.Services.Interfaces;
using SofyFlix.API.WebSocket;
using SofyFlix.Domain.DTOs.WebSocket;

namespace SofyFlix.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VideoController : ControllerBase
{
    private readonly IRoomService _roomService;
    private readonly ILogger<VideoController> _logger;
    private readonly RoomWebSocketHandler _webSocketHandler;

    public VideoController(IRoomService roomService, ILogger<VideoController> logger, RoomWebSocketHandler webSocketHandler)
    {
        _roomService = roomService;
        _logger = logger;
        _webSocketHandler = webSocketHandler;
    }

    /// <summary>
    /// Get current video state for a room
    /// </summary>
    /// <param name="roomId">Room ID</param>
    /// <returns>Current video state</returns>
    [HttpGet("room/{roomId}/state")]
    public async Task<ActionResult<VideoStateDTO>> GetVideoState(string roomId)
    {
        try
        {
            // Get user ID from JWT token
            var userId = User.FindFirst("sub")?.Value ?? User.FindFirst("id")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized("User ID not found in token");
            }

            // Check if user is in the room
            var isUserInRoom = await _roomService.IsUserInRoomAsync(roomId, userId);
            if (!isUserInRoom)
            {
                return Forbid("User is not a member of this room");
            }

            // Get video state
            var videoState = await _roomService.GetVideoStateAsync(roomId);
            
            if (videoState == null)
            {
                // Initialize video state if it doesn't exist
                videoState = await _roomService.InitializeVideoStateAsync(roomId);
            }

            _logger.LogInformation($"Video state retrieved for room {roomId} by user {userId}");
            
            return Ok(videoState);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error getting video state for room {roomId}: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Change video in a room (only room owner)
    /// </summary>
    /// <param name="roomId">Room ID</param>
    /// <param name="request">Video change request</param>
    /// <returns>Updated video state</returns>
    [HttpPost("room/{roomId}/change")]
    public async Task<ActionResult<VideoStateDTO>> ChangeVideo(string roomId, [FromBody] ChangeVideoRequestDTO request)
    {
        try
        {
            // Validate request
            if (request == null || string.IsNullOrWhiteSpace(request.VideoId))
            {
                return BadRequest("Video ID is required");
            }

            // Get user ID and username from JWT token
            var userId = User.FindFirst("sub")?.Value ?? User.FindFirst("id")?.Value;
            var username = User.FindFirst("name")?.Value ?? User.FindFirst("username")?.Value ?? "Unknown";
            
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized("User ID not found in token");
            }

            // Change video
            var result = await _roomService.ChangeVideoAsync(roomId, userId, request.VideoId, request.VideoTitle ?? "");
            
            if (!result.IsSuccess)
            {
                return BadRequest(result.Message);
            }

            // Send real-time notification to all connected users in the room
            var videoStateMessage = new WebSocketMessage
            {
                Type = "video_changed",
                RoomId = roomId,
                UserId = userId,
                Timestamp = DateTime.UtcNow,
                Data = result.Data
            };

            await _webSocketHandler.BroadcastToRoom(roomId, videoStateMessage);
            
            _logger.LogInformation($"Video changed for room {roomId} by user {userId}: {request.VideoTitle}");
            
            return Ok(result.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error changing video for room {roomId}: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Control video playback (play, pause, seek)
    /// </summary>
    /// <param name="roomId">Room ID</param>
    /// <param name="request">Video control request</param>
    /// <returns>Updated video state</returns>
    [HttpPost("room/{roomId}/control")]
    public async Task<ActionResult<VideoStateDTO>> ControlVideo(string roomId, [FromBody] VideoControlMessageDTO request)
    {
        try
        {
            // Validate request
            if (request == null || string.IsNullOrWhiteSpace(request.Type))
            {
                return BadRequest("Control type is required");
            }

            // Get user ID and username from JWT token
            var userId = User.FindFirst("sub")?.Value ?? User.FindFirst("id")?.Value;
            var username = User.FindFirst("name")?.Value ?? User.FindFirst("username")?.Value ?? "Unknown";
            
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized("User ID not found in token");
            }

            // Set request properties
            request.RoomId = roomId;
            request.UserId = userId;
            request.Username = username;
            request.Timestamp = DateTime.UtcNow;

            // Update video state
            var result = await _roomService.UpdateVideoStateAsync(roomId, userId, request);
            
            if (!result.IsSuccess)
            {
                return BadRequest(result.Message);
            }

            // Send real-time notification to all connected users in the room
            var videoStateMessage = new WebSocketMessage
            {
                Type = "video_state_update",
                RoomId = roomId,
                UserId = userId,
                Timestamp = DateTime.UtcNow,
                Data = result.Data
            };

            await _webSocketHandler.BroadcastToRoom(roomId, videoStateMessage);
            
            _logger.LogInformation($"Video control processed for room {roomId} by user {userId}: {request.Type}");
            
            return Ok(result.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error controlling video for room {roomId}: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }
}

public class ChangeVideoRequestDTO
{
    public string VideoId { get; set; } = string.Empty;
    public string? VideoTitle { get; set; }
}
