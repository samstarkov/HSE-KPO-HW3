using FileAnalysisService.DTO;

namespace FileAnalysisService.Services.Interfaces;

public interface IFileStorageClient
{
    Task<FileDto?> GetFileAsync(Guid fileId);
}