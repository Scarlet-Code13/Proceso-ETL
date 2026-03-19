namespace Domain.Models;

public class CommentRecord
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public string? AuthorName { get; set; }
    public string? AuthorEmail { get; set; }
    public string? Body { get; set; }
    public string? SourceApi { get; set; }
    public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;
}