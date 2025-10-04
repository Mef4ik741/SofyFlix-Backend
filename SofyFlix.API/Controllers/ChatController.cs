using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SofyFlix.API.Services.Interfaces;
using SofyFlix.API.WebSocket;
using SofyFlix.Domain.DTOs.Chat;
using SofyFlix.Domain.DTOs.WebSocket;

namespace SofyFlix.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IRoomService _roomService;
    private readonly ILogger<ChatController> _logger;
    private readonly RoomWebSocketHandler _webSocketHandler;

    public ChatController(IRoomService roomService, ILogger<ChatController> logger, RoomWebSocketHandler webSocketHandler)
    {
        _roomService = roomService;
        _logger = logger;
        _webSocketHandler = webSocketHandler;
    }

    /// <summary>
    /// Send a chat message to a specific room
    /// </summary>
    /// <param name="roomId">Room ID</param>
    /// <param name="request">Message content</param>
    /// <returns>Sent message details</returns>
    [HttpPost("room/{roomId}/messages")]
    public async Task<ActionResult<ChatMessageDTO>> SendMessage(string roomId, [FromBody] SendMessageRequestDTO request)
    {
        try
        {
            // Validate request
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest("Message content is required");
            }

            if (request.Message.Length > 1000)
            {
                return BadRequest("Message is too long (max 1000 characters)");
            }

            // Get user ID and username from JWT token
            var userId = User.FindFirst("sub")?.Value ?? User.FindFirst("id")?.Value;
            var username = User.FindFirst("name")?.Value ?? User.FindFirst("username")?.Value ?? "Unknown";
            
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

            // Save message to database
            var savedMessage = await _roomService.SaveChatMessageAsync(roomId, userId, username, request.Message.Trim());
            
            // Send real-time notification to all connected users in the room
            var chatWebSocketMessage = new ChatWebSocketMessageDTO
            {
                Type = "chat_message",
                RoomId = savedMessage.RoomId,
                MessageId = savedMessage.Id,
                UserId = savedMessage.UserId,
                Username = savedMessage.Username,
                Message = savedMessage.Message,
                SentAt = savedMessage.SentAt,
                IsSystemMessage = savedMessage.IsSystemMessage
            };

            var webSocketMessage = new WebSocketMessage
            {
                Type = "chat_message",
                Data = chatWebSocketMessage
            };

            await _webSocketHandler.BroadcastToRoom(roomId, webSocketMessage);
            
            _logger.LogInformation($"Message sent to room {roomId} by user {userId}: {request.Message}");
            
            return Ok(savedMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error sending message to room {roomId}: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Get chat messages for a specific room
    /// </summary>
    /// <param name="roomId">Room ID</param>
    /// <param name="limit">Number of messages to retrieve (default: 50, max: 100)</param>
    /// <returns>List of chat messages</returns>
    [HttpGet("room/{roomId}/messages")]
    public async Task<ActionResult<List<ChatMessageDTO>>> GetChatMessages(string roomId, [FromQuery] int limit = 50)
    {
        try
        {
            // Validate limit
            if (limit <= 0 || limit > 100)
            {
                limit = 50;
            }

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

            // Get chat messages
            var messages = await _roomService.GetChatMessagesAsync(roomId, limit);
            
            _logger.LogInformation($"Retrieved {messages.Count} chat messages for room {roomId}, user {userId}");
            
            return Ok(messages);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error getting chat messages for room {roomId}: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }
}
