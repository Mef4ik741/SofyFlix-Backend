namespace SofyFlix.Domain.DTOs;

public record UpdateUserRequest(
    string? Name, 
    string? Surname, 
    string? Username, 
    string? Email,
    string? Password,
    bool? IsConfirmed,
    DateTime? CreatedAt, 
    List<string>? RoleIds
);