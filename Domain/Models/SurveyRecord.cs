namespace Domain.Models;

public class SurveyRecord
{
    public int Id { get; set; }
    public string? RespondentName { get; set; }
    public string? Department { get; set; }
    public int SatisfactionScore { get; set; }
    public string? Comments { get; set; }
    public DateTime SurveyDate { get; set; }
    public string? SourceFile { get; set; }
    public DateTime ExtractedAt { get; set; } = DateTime.UtcNow;
}