namespace FileAnalysisService.DTO;

public class AnalysisResultDto
{
    public Guid Id { get; set; }
    public Guid FileId { get; set; }
    public int ParagraphCount { get; set; }
    public int WordCount { get; set; }
    public int CharacterCount { get; set; }
    public DateTime AnalysisDate { get; set; }
}

public class FileDto
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? FileHash { get; set; }
    public DateTime CreatedAt { get; set; }
}