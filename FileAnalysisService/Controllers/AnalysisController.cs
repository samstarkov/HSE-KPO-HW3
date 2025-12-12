using Microsoft.AspNetCore.Mvc;
using FileAnalysisService.DTO;
using FileAnalysisService.Services.Interfaces;

namespace FileAnalysisService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnalysisController : ControllerBase
{
    private readonly ITextAnalysisService analysisService;
    private readonly IComparisonService comparisonService;
    private readonly ILogger<AnalysisController> logger;

    public AnalysisController(
        ITextAnalysisService textAnalysisService,
        IComparisonService fileComparisonService,
        ILogger<AnalysisController> loggerInstance)
    {
        analysisService = textAnalysisService;
        comparisonService = fileComparisonService;
        logger = loggerInstance;
    }

    [HttpPost("analyze/{fileId}")]
    public async Task<IActionResult> PerformTextAnalysis(Guid fileId)
    {
        try
        {
            AnalysisResultDto analysisResult = await analysisService.AnalyzeFileAsync(fileId);
            return Ok(analysisResult);
        }
        catch (ArgumentException argEx)
        {
            logger.LogWarning(argEx, "File {FileId} not found", fileId);
            return NotFound(new { Error = argEx.Message });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error during file analysis {FileId}", fileId);
            return StatusCode(500, new { Error = "Error during file analysis" });
        }
    }

    [HttpGet("{fileId}")]
    public async Task<IActionResult> RetrieveAnalysisData(Guid fileId)
    {
        try
        {
            var analysisData = await analysisService.GetAnalysisAsync(fileId);

            if (analysisData == null)
                return NotFound(new { Error = "Analysis for this file not found" });

            return Ok(analysisData);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error while retrieving analysis for file {FileId}", fileId);
            return StatusCode(500, new { Error = "Error while retrieving analysis" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> RetrieveAllAnalyses()
    {
        try
        {
            var allAnalyses = await analysisService.GetAllAnalysesAsync();
            return Ok(allAnalyses);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error while retrieving analysis list");
            return StatusCode(500, new { Error = "Error while retrieving analysis list" });
        }
    }

    [HttpPost("compare")]
    public async Task<IActionResult> ExecuteComparison([FromBody] ComparisonRequestDto requestData)
    {
        try
        {
            if (string.IsNullOrEmpty(requestData.FirstFileId) ||
                string.IsNullOrEmpty(requestData.SecondFileId))
                return BadRequest(new { Error = "Valid file IDs must be specified" });

            ComparisonResultDto comparisonResult = await comparisonService.CompareFilesAsync(
                requestData.FirstFileId, requestData.SecondFileId);

            return Ok(comparisonResult);
        }
        catch (ArgumentException argEx)
        {
            logger.LogWarning(argEx, "Validation error during file comparison");
            return BadRequest(new { Error = argEx.Message });
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error during file comparison {FileId1} and {FileId2}",
                requestData.FirstFileId, requestData.SecondFileId);
            return StatusCode(500, new { Error = "Error during file comparison" });
        }
    }
}