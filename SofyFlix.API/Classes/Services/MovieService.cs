using Google.Apis.YouTube.v3;
using SofyFlix.API.Classes.Interfeces;
using SofyFlix.Domain.DTOs;

namespace SofyFlix.API.Classes.Services;

public class MovieService : IMovieService
{
    private readonly IYouTubeService _youtubeService;

    public MovieService(IYouTubeService youtubeService)
    {
        _youtubeService = youtubeService;
    }

    public async Task<List<YouTubeVideoResult>> SearchMoviesAsync(string query)
    {
        var searchRequest = _youtubeService.Client.Search.List("snippet");
        searchRequest.Q = query;
        searchRequest.Type = "video";
        searchRequest.VideoEmbeddable = SearchResource.ListRequest.VideoEmbeddableEnum.True__;
        searchRequest.MaxResults = 10;

        var searchResponse = await searchRequest.ExecuteAsync();

        var movies = searchResponse.Items.Select(item => new YouTubeVideoResult(
            item.Snippet.Title,
            $"https://www.youtube.com/embed/{item.Id.VideoId}",
            item.Snippet.Description,
            item.Snippet.Thumbnails.Default__.Url
        )).ToList();

        return movies;
    }
}