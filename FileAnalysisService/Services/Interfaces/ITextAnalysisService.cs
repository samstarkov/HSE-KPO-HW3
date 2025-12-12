using FileAnalysisService.DTO;

namespace FileAnalysisService.Services.Interfaces;

public interface ITextAnalysisService
{
    Task<AnalysisResultDto> AnalyzeFileAsync(Guid fileId);
    Task<AnalysisResultDto?> GetAnalysisAsync(Guid fileId);
    Task<IEnumerable<AnalysisResultDto>> GetAllAnalysesAsync();
}
