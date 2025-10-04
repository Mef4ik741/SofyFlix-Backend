using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SofyFlix.API.Classes.Interfeces;
using SofyFlix.Domain.DTOs;

namespace SofyFlix.API.Controllers;
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MovieController : ControllerBase
{
    private readonly IMovieService _movieService;

    public MovieController(IMovieService movieService)
    {
        _movieService = movieService;
    }
    
    [HttpGet("Search")]
    public async Task<ActionResult<List<YouTubeVideoResult>>> SearchMoviesAsync(string query)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return BadRequest("Query parameter is required");
            }

            var movies = await _movieService.SearchMoviesAsync(query);
            return Ok(movies);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }
}