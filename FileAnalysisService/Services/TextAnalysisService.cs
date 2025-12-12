using Microsoft.EntityFrameworkCore;
using FileAnalysisService.Data;
using FileAnalysisService.Models;
using FileAnalysisService.DTO;
using System.Text.RegularExpressions;
using FileAnalysisService.Services.Interfaces;

namespace FileAnalysisService.Services;

public class TextAnalysisService : ITextAnalysisService
{
    private readonly FileAnalysisContext dbContext;
    private readonly IFileStorageClient storageClient;
    private readonly ILogger<TextAnalysisService> logger;

    public TextAnalysisService(
        FileAnalysisContext context,
        IFileStorageClient fileStorageClient,
        ILogger<TextAnalysisService> loggerInstance)
    {
        dbContext = context;
        storageClient = fileStorageClient;
        logger = loggerInstance;
    }

    public async Task<AnalysisResultDto> AnalyzeFileAsync(Guid fileId)
    {
        var existingAnalysis = await GetAnalysisAsync(fileId);
        if (existingAnalysis != null)
        {
            logger.LogInformation("Analysis for file {FileId} already exists", fileId);
            return existingAnalysis;
        }

        var fileData = await storageClient.GetFileAsync(fileId);
        if (fileData == null)
        {
            throw new ArgumentException($"File with ID {fileId} not found");
        }

        TextAnalysisData analysisData = AnalyzeTextContent(fileData.Content);

        AnalysisResult analysisEntity = new AnalysisResult
        {
            FileId = fileId,
            ParagraphCount = analysisData.ParagraphCount,
            WordCount = analysisData.WordCount,
            CharacterCount = analysisData.CharacterCount
        };

        try
        {
            await dbContext.AnalysisResults.AddAsync(analysisEntity);
            await dbContext.SaveChangesAsync();

            logger.LogInformation("File analysis {FileId} completed", fileId);

            return ConvertToAnalysisResultDto(analysisEntity);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error saving analysis for file {FileId}", fileId);
            throw new InvalidOperationException("Error saving analysis results", generalEx);
        }
    }

    public async Task<AnalysisResultDto?> GetAnalysisAsync(Guid fileId)
    {
        var analysisEntity = await dbContext.AnalysisResults
            .Where(ar => ar.FileId == fileId)
            .FirstOrDefaultAsync();

        return analysisEntity != null ? ConvertToAnalysisResultDto(analysisEntity) : null;
    }

    public async Task<IEnumerable<AnalysisResultDto>> GetAllAnalysesAsync()
    {
        List<AnalysisResult> analysisEntities = await dbContext.AnalysisResults
            .OrderByDescending(ar => ar.AnalysisDate)
            .ToListAsync();

        return analysisEntities.Select(ConvertToAnalysisResultDto);
    }

    private static TextAnalysisData AnalyzeTextContent(string textContent)
    {
        if (string.IsNullOrWhiteSpace(textContent))
        {
            return new TextAnalysisData
            {
                ParagraphCount = 0,
                WordCount = 0,
                CharacterCount = 0
            };
        }

        int characterTotal = textContent.Length;

        string[] paragraphsArray = Regex.Split(textContent, @"\r?\n\s*\r?\n")
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .ToArray();

        int paragraphTotal = paragraphsArray.Length;

        List<string> wordsList = Regex.Matches(textContent.ToLowerInvariant(), @"\b[а-яёa-z]+\b")
            .Cast<Match>()
            .Select(match => match.Value)
            .Where(word => word.Length > 0)
            .ToList();

        int wordTotal = wordsList.Count;

        return new TextAnalysisData
        {
            ParagraphCount = paragraphTotal,
            WordCount = wordTotal,
            CharacterCount = characterTotal
        };
    }

    private static AnalysisResultDto ConvertToAnalysisResultDto(AnalysisResult analysisEntity)
    {
        return new AnalysisResultDto
        {
            Id = analysisEntity.Id,
            FileId = analysisEntity.FileId,
            ParagraphCount = analysisEntity.ParagraphCount,
            WordCount = analysisEntity.WordCount,
            CharacterCount = analysisEntity.CharacterCount,
            AnalysisDate = analysisEntity.AnalysisDate
        };
    }

    private class TextAnalysisData
    {
        public int ParagraphCount { get; set; }
        public int WordCount { get; set; }
        public int CharacterCount { get; set; }
    }
}