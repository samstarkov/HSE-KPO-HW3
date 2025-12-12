using Microsoft.AspNetCore.Mvc;
using FileStoringService.DTO;
using FileStoringService.Services.Interfaces;

namespace FileStoringService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly IFileStorageService storageService;
    private readonly ILogger<FilesController> logger;

    public FilesController(IFileStorageService fileStorageService, ILogger<FilesController> loggerInstance)
    {
        storageService = fileStorageService;
        logger = loggerInstance;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> ProcessFileUpload(IFormFile inputFile)
    {
        try
        {
            if (inputFile == null || inputFile.Length == 0)
                return BadRequest(new { Error = "No file selected or file is empty" });

            var uploadResult = await storageService.UploadFileAsync(inputFile);
            return Ok(uploadResult);
        }
        catch (ArgumentException argEx)
        {
            logger.LogWarning(argEx, "Validation error during file upload");
            return BadRequest(new { Error = argEx.Message });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error during file upload");
            return StatusCode(500, new { Error = "Internal server error" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> RetrieveAllFiles()
    {
        try
        {
            var allFiles = await storageService.GetAllFilesAsync();
            return Ok(allFiles);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error while retrieving file list");
            return StatusCode(500, new { Error = "Error while retrieving file list" });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> RetrieveFileById(Guid id)
    {
        try
        {
            var fileData = await storageService.GetFileAsync(id);

            if (fileData == null)
                return NotFound(new { Error = "File not found" });

            return Ok(fileData);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error while retrieving file {FileId}", id);
            return StatusCode(500, new { Error = "Error while retrieving file" });
        }
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchFilesByName([FromQuery] string searchTerm)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return BadRequest(new { Error = "Search query cannot be empty" });

            var searchResults = await storageService.SearchFilesAsync(searchTerm);
            return Ok(searchResults);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error while searching files with query: {SearchTerm}", searchTerm);
            return StatusCode(500, new { Error = "Error while searching files" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> RemoveFile(Guid id)
    {
        try
        {
            bool deleteSuccess = await storageService.DeleteFileAsync(id);

            if (!deleteSuccess)
                return NotFound(new { Error = "File not found" });

            return Ok(new { Message = "File deleted", FileId = id });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error while deleting file {FileId}", id);
            return StatusCode(500, new { Error = "Error while deleting file" });
        }
    }
}