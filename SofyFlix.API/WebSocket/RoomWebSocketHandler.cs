using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using SofyFlix.API.Services.Interfaces;
using SofyFlix.Domain.DTOs.Chat;
using SofyFlix.Domain.DTOs.WebSocket;

namespace SofyFlix.API.WebSocket;

public class RoomWebSocketHandler
{
    private readonly ConcurrentDictionary<string, WebSocketConnection> _connections = new();
    private readonly ConcurrentDictionary<string, HashSet<string>> _roomConnections = new();
    private readonly ILogger<RoomWebSocketHandler> _logger;
    private readonly IServiceProvider _serviceProvider;

    public RoomWebSocketHandler(ILogger<RoomWebSocketHandler> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    public async Task HandleWebSocketAsync(System.Net.WebSockets.WebSocket webSocket, string connectionId, string roomId, string userId, string username)
    {
        var connection = new WebSocketConnection
        {
            Id = connectionId,
            WebSocket = webSocket,
            RoomId = roomId,
            UserId = userId,
            Username = username,
            ConnectedAt = DateTime.UtcNow
        };

        _connections.TryAdd(connectionId, connection);
        
        // Add to room
        _roomConnections.AddOrUpdate(roomId, 
            new HashSet<string> { connectionId }, 
            (key, existing) => { existing.Add(connectionId); return existing; });

        // Notify room about new participant
        await BroadcastToRoom(roomId, new WebSocketMessage
        {
            Type = "room_update",
            RoomId = roomId,
            UserId = userId,
            Data = new RoomUpdateMessage
            {
                Action = "user_joined",
                Username = username,
                ParticipantCount = _roomConnections[roomId].Count
            }
        }, connectionId);

        try
        {
            await HandleMessages(connection);
        }
        finally
        {
            await RemoveConnection(connectionId);
        }
    }

    private async Task HandleMessages(WebSocketConnection connection)
    {
        var buffer = new byte[4096];
        
        while (connection.WebSocket.State == WebSocketState.Open)
        {
            try
            {
                var result = await connection.WebSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var messageJson = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    var message = JsonSerializer.Deserialize<WebSocketMessage>(messageJson);
                    
                    if (message != null)
                    {
                        await ProcessMessage(connection, message);
                    }
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }
            }
            catch (WebSocketException ex)
            {
                _logger.LogWarning($"WebSocket error for connection {connection.Id}: {ex.Message}");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error handling message for connection {connection.Id}: {ex.Message}");
            }
        }
    }

    private async Task ProcessMessage(WebSocketConnection connection, WebSocketMessage message)
    {
        message.UserId = connection.UserId;
        message.RoomId = connection.RoomId;
        message.Timestamp = DateTime.UtcNow;

        switch (message.Type)
        {
            case "video_control":
                await HandleVideoControl(connection, message);
                break;
            case "chat_message":
                await HandleChatMessage(connection, message);
                break;
            case "ping":
                await SendToConnection(connection.Id, new WebSocketMessage
                {
                    Type = "pong",
                    RoomId = connection.RoomId,
                    UserId = connection.UserId
                });
                break;
        }
    }

    private async Task HandleVideoControl(WebSocketConnection connection, WebSocketMessage message)
    {
        if (message.Data is JsonElement jsonElement)
        {
            try
            {
                var videoControl = JsonSerializer.Deserialize<VideoControlMessageDTO>(jsonElement.GetRawText());
                if (videoControl != null)
                {
                    // Set connection info
                    videoControl.RoomId = connection.RoomId;
                    videoControl.UserId = connection.UserId;
                    videoControl.Username = connection.Username;
                    videoControl.Timestamp = DateTime.UtcNow;

                    // Update video state in database using scoped service
                    using var scope = _serviceProvider.CreateScope();
                    var roomService = scope.ServiceProvider.GetRequiredService<IRoomService>();
                    
                    var result = await roomService.UpdateVideoStateAsync(connection.RoomId, connection.UserId, videoControl);
                    
                    if (result.IsSuccess)
                    {
                        // Create WebSocket message to broadcast
                        var videoStateMessage = new WebSocketMessage
                        {
                            Type = "video_state_update",
                            RoomId = connection.RoomId,
                            UserId = connection.UserId,
                            Timestamp = DateTime.UtcNow,
                            Data = result.Data
                        };

                        // Broadcast to all users in the room
                        await BroadcastToRoom(connection.RoomId, videoStateMessage, connection.Id);
                        
                        _logger.LogInformation($"Video control processed for room {connection.RoomId} by user {connection.UserId}: {videoControl.Type}");
                    }
                    else
                    {
                        // Send error message back to the user
                        var errorMessage = new WebSocketMessage
                        {
                            Type = "error",
                            RoomId = connection.RoomId,
                            UserId = connection.UserId,
                            Data = new { message = result.Message, type = "video_control_error" }
                        };
                        
                        await SendToConnection(connection.Id, errorMessage);
                        _logger.LogWarning($"Video control failed for room {connection.RoomId} by user {connection.UserId}: {result.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error handling video control: {ex.Message}");
                
                // Send error message back to the user
                var errorMessage = new WebSocketMessage
                {
                    Type = "error",
                    RoomId = connection.RoomId,
                    UserId = connection.UserId,
                    Data = new { message = "Failed to process video control", type = "video_control_error" }
                };
                
                await SendToConnection(connection.Id, errorMessage);
            }
        }
    }

    private async Task HandleChatMessage(WebSocketConnection connection, WebSocketMessage message)
    {
        if (message.Data is JsonElement jsonElement)
        {
            try
            {
                var chatRequest = JsonSerializer.Deserialize<SendMessageRequestDTO>(jsonElement.GetRawText());
                if (chatRequest != null && !string.IsNullOrWhiteSpace(chatRequest.Message))
                {
                    // Save message to database using scoped service
                    using var scope = _serviceProvider.CreateScope();
                    var roomService = scope.ServiceProvider.GetRequiredService<IRoomService>();
                    var savedMessage = await roomService.SaveChatMessageAsync(
                        connection.RoomId, 
                        connection.UserId, 
                        connection.Username, 
                        chatRequest.Message.Trim());

                    // Create WebSocket message to broadcast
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

                    // Broadcast to all users in the room
                    await BroadcastToRoom(connection.RoomId, new WebSocketMessage
                    {
                        Type = "chat_message",
                        RoomId = connection.RoomId,
                        UserId = connection.UserId,
                        Data = chatWebSocketMessage,
                        Timestamp = DateTime.UtcNow
                    });

                    _logger.LogInformation($"Chat message broadcasted: Room {connection.RoomId}, User {connection.Username}: {chatRequest.Message}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error handling chat message: {ex.Message}");
            }
        }
    }

    public async Task BroadcastToRoom(string roomId, WebSocketMessage message, string? excludeConnectionId = null)
    {
        if (!_roomConnections.TryGetValue(roomId, out var connectionIds))
            return;

        var messageJson = JsonSerializer.Serialize(message);
        var messageBytes = Encoding.UTF8.GetBytes(messageJson);

        var tasks = connectionIds
            .Where(id => id != excludeConnectionId && _connections.ContainsKey(id))
            .Select(async connectionId =>
            {
                if (_connections.TryGetValue(connectionId, out var connection) && 
                    connection.WebSocket.State == WebSocketState.Open)
                {
                    try
                    {
                        await connection.WebSocket.SendAsync(
                            new ArraySegment<byte>(messageBytes),
                            WebSocketMessageType.Text,
                            true,
                            CancellationToken.None);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning($"Failed to send message to connection {connectionId}: {ex.Message}");
                        await RemoveConnection(connectionId);
                    }
                }
            });

        await Task.WhenAll(tasks);
    }

    private async Task SendToConnection(string connectionId, WebSocketMessage message)
    {
        if (_connections.TryGetValue(connectionId, out var connection) && 
            connection.WebSocket.State == WebSocketState.Open)
        {
            var messageJson = JsonSerializer.Serialize(message);
            var messageBytes = Encoding.UTF8.GetBytes(messageJson);

            try
            {
                await connection.WebSocket.SendAsync(
                    new ArraySegment<byte>(messageBytes),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to send message to connection {connectionId}: {ex.Message}");
                await RemoveConnection(connectionId);
            }
        }
    }

    private async Task RemoveConnection(string connectionId)
    {
        if (_connections.TryRemove(connectionId, out var connection))
        {
            // Remove from room
            if (_roomConnections.TryGetValue(connection.RoomId, out var roomConnections))
            {
                roomConnections.Remove(connectionId);
                
                // Notify room about participant leaving
                await BroadcastToRoom(connection.RoomId, new WebSocketMessage
                {
                    Type = "room_update",
                    RoomId = connection.RoomId,
                    UserId = connection.UserId,
                    Data = new RoomUpdateMessage
                    {
                        Action = "user_left",
                        Username = connection.Username,
                        ParticipantCount = roomConnections.Count
                    }
                });

                // Remove empty room
                if (roomConnections.Count == 0)
                {
                    _roomConnections.TryRemove(connection.RoomId, out _);
                }
            }

            // Close WebSocket if still open
            if (connection.WebSocket.State == WebSocketState.Open)
            {
                try
                {
                    await connection.WebSocket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure, 
                        "Connection closed", 
                        CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Error closing WebSocket for connection {connectionId}: {ex.Message}");
                }
            }
        }
    }

    public int GetRoomParticipantCount(string roomId)
    {
        return _roomConnections.TryGetValue(roomId, out var connections) ? connections.Count : 0;
    }

    public List<string> GetRoomParticipants(string roomId)
    {
        if (!_roomConnections.TryGetValue(roomId, out var connectionIds))
            return new List<string>();

        return connectionIds
            .Where(id => _connections.ContainsKey(id))
            .Select(id => _connections[id].Username)
            .ToList();
    }
}

public class WebSocketConnection
{
    public string Id { get; set; } = string.Empty;
    public System.Net.WebSockets.WebSocket WebSocket { get; set; } = null!;
    public string RoomId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public DateTime ConnectedAt { get; set; }
}
