namespace SofyFlix.Domain.DTOs;

public record UpsertRoleRequestDto(string RoleName, string? RoleId=null);
