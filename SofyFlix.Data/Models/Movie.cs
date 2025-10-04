namespace SofyFlix.Data.Models;

public class Movie
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string EmbedUrl { get; set; } // https://www.youtube.com/embed/...
    public string ThumbnailUrl { get; set; }
    public List<MovieTag> Tags { get; set; }
}