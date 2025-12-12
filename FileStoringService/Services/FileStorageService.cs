using Microsoft.EntityFrameworkCore;
using FileStoringService.Data;
using FileStoringService.Models;
using FileStoringService.DTO;
using System.Text;
using FileStoringService.Services.Interfaces;

namespace FileStoringService.Services;

public class FileStorageService : IFileStorageService
{
    private readonly FileStorageContext dbContext;
    private readonly IFileHashService hashService;
    private readonly IConfiguration configuration;
    private readonly ILogger<FileStorageService> logger;

    private readonly long maximumFileSizeBytes;
    private readonly string[] permittedExtensions;
    private readonly bool deduplicationEnabled;

    public FileStorageService(
        FileStorageContext context,
        IFileHashService fileHashService,
        IConfiguration config,
        ILogger<FileStorageService> loggerInstance)
    {
        dbContext = context;
        hashService = fileHashService;
        configuration = config;
        logger = loggerInstance;

        maximumFileSizeBytes = configuration.GetValue<long>("FileStorage:MaxFileSizeBytes", 10 * 1024 * 1024);
        permittedExtensions = configuration.GetSection("FileStorage:AllowedExtensions").Get<string[]>() ?? new[] { ".txt" };
        deduplicationEnabled = configuration.GetValue<bool>("FileStorage:EnableDeduplication", true);
    }

    public async Task<FileDto> UploadFileAsync(IFormFile inputFile)
    {
        ValidateInputFile(inputFile);

        string fileContent;
        using (StreamReader contentReader = new StreamReader(inputFile.OpenReadStream(), Encoding.UTF8))
        {
            fileContent = await contentReader.ReadToEndAsync();
        }

        string computedHash = hashService.ComputeHash(fileContent);

        if (deduplicationEnabled)
        {
            var existingFile = await GetFileByHashAsync(computedHash);
            if (existingFile != null)
            {
                logger.LogInformation("Found duplicate file with hash {Hash}", computedHash);
                return existingFile;
            }
        }

        FileEntity fileEntity = new FileEntity
        {
            FileName = inputFile.FileName,
            Content = fileContent,
            FileHash = computedHash
        };

        try
        {
            await dbContext.Files.AddAsync(fileEntity);
            await dbContext.SaveChangesAsync();

            logger.LogInformation("File {FileName} uploaded successfully with ID {FileId}",
                inputFile.FileName, fileEntity.FileId);

            return ConvertToFileDto(fileEntity);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error saving file {FileName}", inputFile.FileName);
            throw new InvalidOperationException("Error saving file to database", generalEx);
        }
    }

    public async Task<FileDto?> GetFileAsync(Guid fileId)
    {
        var fileEntity = await dbContext.Files
            .Where(f => f.FileId == fileId)
            .FirstOrDefaultAsync();

        return fileEntity != null ? ConvertToFileDto(fileEntity) : null;
    }

    public async Task<List<FileDto>> GetAllFilesAsync()
    {
        List<FileEntity> fileEntities = await dbContext.Files
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return fileEntities.Select(ConvertToFileDto).ToList();
    }

    public async Task<bool> DeleteFileAsync(Guid fileId)
    {
        var fileEntity = await dbContext.Files.FindAsync(fileId);

        if (fileEntity == null)
            return false;

        dbContext.Files.Remove(fileEntity);
        await dbContext.SaveChangesAsync();

        logger.LogInformation("File {FileId} deleted", fileId);

        return true;
    }

    public async Task<FileDto?> GetFileByHashAsync(string fileHash)
    {
        var fileEntity = await dbContext.Files
            .Where(f => f.FileHash == fileHash)
            .FirstOrDefaultAsync();

        return fileEntity != null ? ConvertToFileDto(fileEntity) : null;
    }

    public async Task<List<FileDto>> SearchFilesAsync(string searchQuery)
    {
        List<FileEntity> fileEntities = await dbContext.Files
            .Where(f => f.FileName.Contains(searchQuery))
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return fileEntities.Select(ConvertToFileDto).ToList();
    }

    private void ValidateInputFile(IFormFile inputFile)
    {
        if (inputFile == null || inputFile.Length == 0)
            throw new ArgumentException("No file selected or file is empty");

        if (inputFile.Length > maximumFileSizeBytes)
            throw new ArgumentException($"File size exceeds maximum allowed ({maximumFileSizeBytes / (1024 * 1024)} MB)");

        string fileExtension = Path.GetExtension(inputFile.FileName).ToLowerInvariant();
        if (!permittedExtensions.Contains(fileExtension))
            throw new ArgumentException($"Unsupported file type. Allowed: {string.Join(", ", permittedExtensions)}");

        if (string.IsNullOrWhiteSpace(inputFile.FileName))
            throw new ArgumentException("File name cannot be empty");
    }

    private static FileDto ConvertToFileDto(FileEntity fileEntity)
    {
        return new FileDto
        {
            FileId = fileEntity.FileId,
            FileName = fileEntity.FileName,
            Content = fileEntity.Content,
            FileHash = fileEntity.FileHash,
            CreatedAt = fileEntity.CreatedAt
        };
    }
}