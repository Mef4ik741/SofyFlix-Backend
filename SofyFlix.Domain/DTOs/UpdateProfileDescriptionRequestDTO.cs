namespace SofyFlix.Domain.DTOs;

public record UpdateProfileDescriptionRequestDTO(string UserId, string? Description);