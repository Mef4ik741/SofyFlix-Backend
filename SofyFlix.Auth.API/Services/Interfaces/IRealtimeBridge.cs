namespace SofyFlix.Auth.API.Services.Interfaces;

public interface IRealtimeBridge
{
    Task<bool> NotifyProfileUpdatedAsync(string userId, string username, CancellationToken ct = default);
}
