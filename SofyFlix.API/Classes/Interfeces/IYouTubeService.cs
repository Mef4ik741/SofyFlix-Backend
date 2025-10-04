using Google.Apis.YouTube.v3;
using SofyFlix.Domain.DTOs;

namespace SofyFlix.API.Classes.Interfeces;

public interface IYouTubeService
{
    YouTubeService Client { get; }
    Task<List<YouTubeVideoResult>> Search(string query, int maxResults = 10);
}