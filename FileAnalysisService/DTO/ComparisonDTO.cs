namespace FileAnalysisService.DTO;

public class ComparisonResultDto
{
    public Guid Id { get; set; }
    public Guid FirstFileId { get; set; }
    public Guid SecondFileId { get; set; }
    public decimal SimilarityPercentage { get; set; }
    public bool IsPlagiarism { get; set; }
    public DateTime ComparisonDate { get; set; }
    public string AlgorithmUsed { get; set; } = string.Empty;
}

public class ComparisonRequestDto
{
    public string FirstFileId { get; set; } = string.Empty;
    public string SecondFileId { get; set; } = string.Empty;
}