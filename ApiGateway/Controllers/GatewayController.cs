using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GatewayController : ControllerBase
{
    private readonly HttpClient client;
    private readonly ServiceUrls serviceUrls;
    private readonly ILogger<GatewayController> logger;

    public GatewayController(
        HttpClient httpClient,
        IOptions<ServiceUrls> serviceUrlsOptions,
        ILogger<GatewayController> loggerInstance)
    {
        client = httpClient;
        serviceUrls = serviceUrlsOptions.Value;
        logger = loggerInstance;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> ProcessUpload(IFormFile inputFile)
    {
        logger.LogInformation("Processing file upload: {FileName} ({Size} bytes)",
            inputFile?.FileName, inputFile?.Length);

        try
        {
            if (inputFile == null || inputFile.Length == 0)
                return BadRequest(new { Error = "No file selected or file is empty" });

            if (!inputFile.FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Error = "Only .txt files are supported" });

            if (inputFile.Length > 10 * 1024 * 1024)
                return BadRequest(new { Error = "File size should not exceed 10MB" });

            using MultipartFormDataContent formData = new MultipartFormDataContent();
            using Stream fileStream = inputFile.OpenReadStream();
            using StreamContent streamData = new StreamContent(fileStream);

            streamData.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");

            formData.Add(streamData, "inputFile", inputFile.FileName);

            string uploadUrl = $"{serviceUrls.FileStoringService}/api/files/upload";
            logger.LogInformation("Sending file to: {UploadUrl}", uploadUrl);

            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            HttpResponseMessage uploadResponse = await client.PostAsync(uploadUrl, formData, cts.Token);

            logger.LogInformation("Response status: {StatusCode}", uploadResponse.StatusCode);

            if (!uploadResponse.IsSuccessStatusCode)
            {
                string errorContent = await uploadResponse.Content.ReadAsStringAsync();
                logger.LogError("File storing service returned {StatusCode}: {ErrorContent}",
                    uploadResponse.StatusCode, errorContent);

                return StatusCode((int)uploadResponse.StatusCode,
                    new { Error = $"Error while saving file: {errorContent}" });
            }

            string uploadResult = await uploadResponse.Content.ReadAsStringAsync();
            logger.LogInformation("File uploaded successfully: {Result}", uploadResult);

            return Ok(uploadResult);
        }
        catch (TaskCanceledException)
        {
            logger.LogError("Upload request timeout");
            return StatusCode(408, new { Error = "Upload request timeout" });
        }
        catch (HttpRequestException httpEx)
        {
            logger.LogError(httpEx, "Connection error with File Storing Service");
            return StatusCode(503, new { Error = "File storage service is unavailable" });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error during file upload");
            return StatusCode(500, new { Error = "Internal server error" });
        }
    }

    [HttpGet("files")]
    public async Task<IActionResult> RetrieveFileList()
    {
        try
        {
            HttpResponseMessage listResponse = await client.GetAsync(
                $"{serviceUrls.FileStoringService}/api/files");

            if (!listResponse.IsSuccessStatusCode)
            {
                logger.LogError($"File storing service returned {listResponse.StatusCode}");
                return StatusCode(500, new { Error = "Error while retrieving file list" });
            }

            string listResult = await listResponse.Content.ReadAsStringAsync();
            return Ok(listResult);
        }
        catch (HttpRequestException httpEx)
        {
            logger.LogError(httpEx, "Connection error with File Storing Service");
            return StatusCode(503, new { Error = "File storage service is unavailable" });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error while retrieving file list");
            return StatusCode(500, new { Error = "Internal server error" });
        }
    }

    [HttpPost("analyze/{fileId}")]
    public async Task<IActionResult> PerformAnalysis(string fileId)
    {
        try
        {
            HttpResponseMessage fileRetrieveResponse = await client.GetAsync(
                $"{serviceUrls.FileStoringService}/api/files/{fileId}");

            if (fileRetrieveResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
                return NotFound(new { Error = "File not found" });

            if (!fileRetrieveResponse.IsSuccessStatusCode)
            {
                logger.LogError($"File storing service returned {fileRetrieveResponse.StatusCode}");
                return StatusCode(500, new { Error = "Error while retrieving file" });
            }

            string fileData = await fileRetrieveResponse.Content.ReadAsStringAsync();

            StringContent analysisData = new StringContent(fileData, Encoding.UTF8, "text/plain");
            HttpResponseMessage analysisResponse = await client.PostAsync(
                $"{serviceUrls.FileAnalysisService}/api/analysis/analyze/{fileId}", analysisData);

            if (!analysisResponse.IsSuccessStatusCode)
            {
                logger.LogError($"File analysis service returned {analysisResponse.StatusCode}");
                return StatusCode(500, new { Error = "Error during file analysis" });
            }

            string analysisResult = await analysisResponse.Content.ReadAsStringAsync();
            return Ok(analysisResult);
        }
        catch (HttpRequestException httpEx)
        {
            logger.LogError(httpEx, "Connection error with microservices");
            return StatusCode(503, new { Error = "One or more services are unavailable" });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error during file analysis");
            return StatusCode(500, new { Error = "Internal server error" });
        }
    }

    [HttpGet("analysis/{fileId}")]
    public async Task<IActionResult> GetAnalysisResult(string fileId)
    {
        try
        {
            HttpResponseMessage responseData = await client.GetAsync(
                $"{serviceUrls.FileAnalysisService}/api/analysis/{fileId}");

            if (responseData.StatusCode == System.Net.HttpStatusCode.NotFound)
                return NotFound(new { Error = "Analysis not found" });

            if (!responseData.IsSuccessStatusCode)
            {
                logger.LogError($"File analysis service returned {responseData.StatusCode}");
                return StatusCode(500, new { Error = "Error while retrieving analysis" });
            }

            string resultContent = await responseData.Content.ReadAsStringAsync();
            return Ok(resultContent);
        }
        catch (HttpRequestException httpEx)
        {
            logger.LogError(httpEx, "Connection error with File Analysis Service");
            return StatusCode(503, new { Error = "File analysis service is unavailable" });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error while retrieving analysis");
            return StatusCode(500, new { Error = "Internal server error" });
        }
    }

    [HttpPost("compare")]
    public async Task<IActionResult> ExecuteFileComparison([FromBody] FileComparisonRequest requestData)
    {
        try
        {
            if (string.IsNullOrEmpty(requestData.FirstFileId) ||
                string.IsNullOrEmpty(requestData.SecondFileId))
                return BadRequest(new { Error = "Both file IDs must be specified" });

            if (requestData.FirstFileId == requestData.SecondFileId)
                return BadRequest(new { Error = "Cannot compare a file with itself" });

            StringContent requestBody = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(requestData),
                Encoding.UTF8,
                "application/json");

            HttpResponseMessage comparisonResponse = await client.PostAsync(
                $"{serviceUrls.FileAnalysisService}/api/analysis/compare", requestBody);

            if (!comparisonResponse.IsSuccessStatusCode)
            {
                logger.LogError($"File analysis service returned {comparisonResponse.StatusCode}");
                return StatusCode(500, new { Error = "Error during file comparison" });
            }

            string comparisonResult = await comparisonResponse.Content.ReadAsStringAsync();
            return Ok(comparisonResult);
        }
        catch (HttpRequestException httpEx)
        {
            logger.LogError(httpEx, "Connection error with File Analysis Service");
            return StatusCode(503, new { Error = "File analysis service is unavailable" });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error during file comparison");
            return StatusCode(500, new { Error = "Internal server error" });
        }
    }

    [HttpGet("health")]
    public IActionResult CheckHealth()
    {
        return Ok(new
        {
            Status = "Healthy",
            Timestamp = DateTime.UtcNow,
            Service = "API Gateway",
            Version = "1.0.0"
        });
    }
}

public class FileComparisonRequest
{
    public string FirstFileId { get; set; } = string.Empty;

    public string SecondFileId { get; set; } = string.Empty;
}