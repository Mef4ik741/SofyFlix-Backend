using SofyFlix.Domain.DTOs;
using SofyFlix.Domain.DTOs.Response;

namespace SofyFlix.Auth.API.Services.Interfaces;

public interface IAuthService
{
    public Task<TypedResult<object>> LoginAsync(LoginRequestDTO request);
    public Task<TypedResult<object>> LoginByUsernameAsync(LoginByUsernameRequestDTO request);
}