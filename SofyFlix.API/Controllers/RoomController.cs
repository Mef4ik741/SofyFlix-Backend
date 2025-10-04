using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SofyFlix.API.Services.Interfaces;
using SofyFlix.Domain.DTOs.Room;
using System.Security.Claims;

namespace SofyFlix.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoomController : ControllerBase
{
    private readonly IRoomService _roomService;
    private readonly ILogger<RoomController> _logger;

    public RoomController(IRoomService roomService, ILogger<RoomController> logger)
    {
        _roomService = roomService;
        _logger = logger;
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomRequestDTO request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User ID not found in token");

            var room = await _roomService.CreateRoomAsync(request, userId);
            return Ok(room);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error creating room: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpPost("join")]
    public async Task<IActionResult> JoinRoom([FromBody] JoinRoomRequestDTO request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var username = GetCurrentUsername();
            
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(username))
                return Unauthorized("User information not found in token");

            var result = await _roomService.JoinRoomAsync(request.RoomId, userId, username, request.Password);
            
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error joining room: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpPost("leave/{roomId}")]
    public async Task<IActionResult> LeaveRoom(string roomId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User ID not found in token");

            await _roomService.LeaveRoomAsync(roomId, userId);
            return Ok(new { message = "Successfully left the room" });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error leaving room: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpGet("{roomId}")]
    public async Task<IActionResult> GetRoom(string roomId)
    {
        try
        {
            var room = await _roomService.GetRoomAsync(roomId);
            if (room == null)
                return NotFound("Room not found");

            return Ok(room);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error getting room: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetRooms([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var rooms = await _roomService.GetRoomsAsync(page, pageSize);
            return Ok(rooms);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error getting rooms: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpDelete("{roomId}")]
    public async Task<IActionResult> DeleteRoom(string roomId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User ID not found in token");

            var result = await _roomService.DeleteRoomAsync(roomId, userId);
            
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(new { message = "Room deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error deleting room: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    [HttpPut("{roomId}/video")]
    public async Task<IActionResult> UpdateRoomVideo(string roomId, [FromBody] UpdateRoomVideoRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("User ID not found in token");

            var result = await _roomService.UpdateRoomVideoAsync(roomId, userId, request.VideoId, request.VideoTitle, request.VideoUrl);
            
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error updating room video: {ex.Message}");
            return StatusCode(500, "Internal server error");
        }
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub")?.Value;
    }

    private string? GetCurrentUsername()
    {
        return User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirst("name")?.Value;
    }
}

public class UpdateRoomVideoRequest
{
    public string VideoId { get; set; } = string.Empty;
    public string VideoTitle { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
}
