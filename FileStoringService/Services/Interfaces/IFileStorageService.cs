using FileStoringService.DTO;

namespace FileStoringService.Services.Interfaces;

public interface IFileStorageService
{
    Task<FileDto> UploadFileAsync(IFormFile inputFile);
    Task<FileDto?> GetFileAsync(Guid fileId);
    Task<List<FileDto>> GetAllFilesAsync();
    Task<bool> DeleteFileAsync(Guid fileId);
    Task<FileDto?> GetFileByHashAsync(string fileHash);
    Task<List<FileDto>> SearchFilesAsync(string searchQuery);
}

public interface IFileHashService
{
    string ComputeHash(string textContent);
}