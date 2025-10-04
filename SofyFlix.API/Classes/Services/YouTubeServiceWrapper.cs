using Google.Apis.Services;
using Google.Apis.YouTube.v3;
using SofyFlix.API.Classes.Interfeces;
using SofyFlix.Domain.DTOs;

namespace SofyFlix.API.Classes.Services;

public class YouTubeServiceWrapper : IYouTubeService
{
    public YouTubeService Client { get; }

    public YouTubeServiceWrapper(string apiKey)
    {
        Client = new YouTubeService(new BaseClientService.Initializer()
        {
            ApiKey = apiKey,
            ApplicationName = "SofyFlix"
        });
    }

    /// <summary>
    /// Поиск видео на YouTube по ключевым словам
    /// </summary>
    /// <param name="query">Ключевые слова для поиска</param>
    /// <param name="maxResults">Максимальное количество результатов (по умолчанию 10)</param>
    /// <returns>Список объектов с Title, EmbedUrl, Description, ThumbnailUrl</returns>
    public async Task<List<YouTubeVideoResult>> Search(string query, int maxResults = 10)
    {
        var searchRequest = Client.Search.List("snippet");
        searchRequest.Q = query;
        searchRequest.Type = "video";
        searchRequest.VideoEmbeddable = SearchResource.ListRequest.VideoEmbeddableEnum.True__;
        searchRequest.MaxResults = maxResults;
        searchRequest.VideoLicense = SearchResource.ListRequest.VideoLicenseEnum.CreativeCommon;

        var searchResponse = await searchRequest.ExecuteAsync();

        var results = searchResponse.Items.Select(item => 
            new YouTubeVideoResult(
                item.Snippet.Title,
                $"https://www.youtube.com/embed/{item.Id.VideoId}",
                item.Snippet.Description,
                item.Snippet.Thumbnails.Default__.Url
            )
        ).ToList();

        return results;
    }
}

