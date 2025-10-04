using SofyFlix.Domain.DTOs;

namespace SofyFlix.API.Classes.Interfeces;

public interface IMovieService
{
    Task<List<YouTubeVideoResult>> SearchMoviesAsync(string query);
    /*Task GetMovieByIdAsync(int id);
    Task GetMoviesAsync();*/
}