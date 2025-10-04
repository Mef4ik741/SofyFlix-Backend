namespace SofyFlix.Data.Models;

public class MovieTag
{
    public int Id { get; set; }
    public int MovieId { get; set; }
    public string Tag { get; set; } // например: "comedy", "sci-fi", "trailer"
}