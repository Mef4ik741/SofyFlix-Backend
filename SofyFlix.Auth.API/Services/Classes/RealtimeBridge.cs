using SofyFlix.Auth.API.Services.Interfaces;
using SofyFlix.Domain.DTOs;

namespace SofyFlix.Auth.API.Services.Classes;

public class RealtimeBridge : IRealtimeBridge
{
    private readonly HttpClient _http;
    private readonly ILogger<RealtimeBridge> _logger;

    public RealtimeBridge(HttpClient http, ILogger<RealtimeBridge> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<bool> NotifyProfileUpdatedAsync(string userId, string username, CancellationToken ct = default)
    {
        try
        {
            if (_http.BaseAddress == null)
            {
                _logger.LogWarning("Realtime API base address is not configured. Skipping ProfileUpdated notify.");
                return false;
            }

            var payload = new ProfileUpdatedDTO(userId, username ?? string.Empty);
            var resp = await _http.PostAsJsonAsync("/api/realtime/profile-updated", payload, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("ProfileUpdated notify failed: {Status} {Body}", (int)resp.StatusCode, body);
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error notifying ProfileUpdated for {UserId}", userId);
            return false;
        }
    }
}
