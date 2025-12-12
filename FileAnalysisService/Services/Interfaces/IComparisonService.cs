using FileAnalysisService.DTO;

namespace FileAnalysisService.Services.Interfaces;

public interface IComparisonService
{
    Task<ComparisonResultDto> CompareFilesAsync(string firstFileId, string secondFileId);
    Task<ComparisonResultDto?> RetrieveComparisonAsync(string firstFileId, string secondFileId);
    Task<IEnumerable<ComparisonResultDto>> GetAllComparisonsAsync();
}