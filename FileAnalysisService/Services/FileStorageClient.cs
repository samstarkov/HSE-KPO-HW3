using FileAnalysisService.DTO;
using FileAnalysisService.Services.Interfaces;
using System.Text.Json;

namespace FileAnalysisService.Services;

public class FileStorageClient : IFileStorageClient
{
    private readonly HttpClient client;
    private readonly IConfiguration configuration;
    private readonly ILogger<FileStorageClient> logger;

    public FileStorageClient(HttpClient httpClient, IConfiguration config, ILogger<FileStorageClient> loggerInstance)
    {
        client = httpClient;
        configuration = config;
        logger = loggerInstance;

        string baseUrl = configuration.GetValue<string>("Services:FileStoringService", "http://localhost:5001");
        client.BaseAddress = new Uri(baseUrl);
    }

    public async Task<FileDto?> GetFileAsync(Guid fileId)
    {
        try
        {
            HttpResponseMessage responseData = await client.GetAsync($"/api/files/{fileId}");

            if (!responseData.IsSuccessStatusCode)
            {
                if (responseData.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    logger.LogWarning("File {FileId} not found in File Storage Service", fileId);
                    return null;
                }

                logger.LogError("Error retrieving file {FileId}: {StatusCode}", fileId, responseData.StatusCode);
                return null;
            }

            string jsonContent = await responseData.Content.ReadAsStringAsync();
            JsonSerializerOptions jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<FileDto>(jsonContent, jsonOptions);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error contacting File Storage Service for file {FileId}", fileId);
            return null;
        }
    }
}