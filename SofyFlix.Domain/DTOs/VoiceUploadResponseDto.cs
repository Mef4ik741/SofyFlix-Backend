namespace SofyFlix.Domain.DTOs;

public record VoiceUploadResponseDto(bool Success, string FileUrl, string FileName, string Message);