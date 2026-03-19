namespace Domain.Models;

public class ReviewRecord
{
    public int Id { get; set; }
    public string? ProductId { get; set; }
    public string? ReviewerName { get; set; }
    public int Rating { get; set; }
    public string? ReviewText { get; set; }
    public DateTime ReviewDate { get; set; }
    public string? SourceDatabase { get; set; }
    public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;
}