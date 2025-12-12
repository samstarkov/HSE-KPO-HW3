namespace FileStoringService.DTO;

public class FileDto
{
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? FileHash { get; set; }
    public DateTime CreatedAt { get; set; }
}