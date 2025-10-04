namespace SofyFlix.Domain.DTOs;

public record UserProfileResponseDTO(string Id, 
    string Username, 
    string Email,
    string Name, 
    string Surname , 
    string? ImageProfileURL ,
    DateTime CreatedAt);