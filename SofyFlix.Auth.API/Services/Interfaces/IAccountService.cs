using SofyFlix.Domain.DTOs;
using SofyFlix.Domain.DTOs.Response;

namespace SofyFlix.Auth.API.Services.Interfaces;

public interface IAccountService
{
    public Task<Result> RegisterAsync(RegisterRequestDTO request);
    public Task<string> GetIdByNumberAsync(string email);
    
    public Task<Result> UpdateUsernameAsync(UpdateUsernameRequestDTO request);
    public Task<TypedResult<UserProfileResponseDTO>> GetProfileAsync(string userId);

    public Task<TypedResult<UserProfileResponseDTO>> GetProfileByUsernameAsync(string username);
    public Task<TypedResult<List<UserProfileResponseDTO>>> GetProfilesByIdsAsync(List<string> userIds);
}