using Microsoft.EntityFrameworkCore;
using FileAnalysisService.Data;
using FileAnalysisService.Models;
using FileAnalysisService.DTO;
using System.Text.RegularExpressions;
using FileAnalysisService.Services.Interfaces;

namespace FileAnalysisService.Services;

public class ComparisonService : IComparisonService
{
    private readonly FileAnalysisContext dbContext;
    private readonly IFileStorageClient storageClient;
    private readonly ILogger<ComparisonService> logger;

    public ComparisonService(
        FileAnalysisContext context,
        IFileStorageClient fileStorageClient,
        ILogger<ComparisonService> loggerInstance)
    {
        dbContext = context;
        storageClient = fileStorageClient;
        logger = loggerInstance;
    }

    public async Task<ComparisonResultDto> CompareFilesAsync(string firstFileId, string secondFileId)
    {
        logger.LogInformation("Starting comparison of files {FirstFileId} and {SecondFileId}",
            firstFileId, secondFileId);

        try
        {
            if (string.IsNullOrEmpty(firstFileId) || string.IsNullOrEmpty(secondFileId))
            {
                logger.LogError("One or both file IDs are null or empty");
                throw new ArgumentException("File IDs cannot be null or empty");
            }

            if (!Guid.TryParse(firstFileId, out Guid firstGuid) ||
                !Guid.TryParse(secondFileId, out Guid secondGuid))
            {
                logger.LogError("Invalid GUID format for file IDs: {FirstFileId}, {SecondFileId}",
                    firstFileId, secondFileId);
                throw new ArgumentException("Invalid file ID format");
            }

            if (firstGuid == secondGuid)
            {
                logger.LogError("Attempting to compare file with itself: {FirstFileId}", firstFileId);
                throw new ArgumentException("Cannot compare file with itself");
            }

            var existingComparison = await RetrieveComparisonAsync(firstFileId, secondFileId);
            if (existingComparison != null)
            {
                logger.LogInformation("Comparison already exists for files {FirstFileId} and {SecondFileId}",
                    firstFileId, secondFileId);
                return existingComparison;
            }

            logger.LogInformation("Fetching file {FirstFileId}", firstFileId);
            var firstFile = await storageClient.GetFileAsync(firstGuid);
            if (firstFile == null)
            {
                logger.LogError("File {FirstFileId} not found", firstFileId);
                throw new ArgumentException($"File with ID {firstFileId} not found");
            }

            logger.LogInformation("Fetching file {SecondFileId}", secondFileId);
            var secondFile = await storageClient.GetFileAsync(secondGuid);
            if (secondFile == null)
            {
                logger.LogError("File {SecondFileId} not found", secondFileId);
                throw new ArgumentException($"File with ID {secondFileId} not found");
            }

            logger.LogInformation("Both files retrieved successfully. Content lengths: {FirstLength}, {SecondLength}",
                firstFile.Content?.Length ?? 0, secondFile.Content?.Length ?? 0);

            decimal similarityScore = ComputeSimilarity(
                firstFile.Content ?? string.Empty,
                secondFile.Content ?? string.Empty);

            bool plagiarismDetected = similarityScore >= 80.0m;

            logger.LogInformation("Similarity calculated: {SimilarityScore}%, Is plagiarism: {PlagiarismDetected}",
                similarityScore, plagiarismDetected);

            ComparisonResult comparisonEntity = new ComparisonResult
            {
                FirstFileId = firstGuid,
                SecondFileId = secondGuid,
                SimilarityPercentage = similarityScore,
                IsPlagiarism = plagiarismDetected,
                AlgorithmUsed = "cosine_similarity"
            };

            logger.LogInformation("Saving comparison result to database");
            await dbContext.ComparisonResults.AddAsync(comparisonEntity);
            await dbContext.SaveChangesAsync();

            logger.LogInformation("Comparison completed successfully for files {FirstFileId} and {SecondFileId}. Similarity: {SimilarityScore}%",
                firstFileId, secondFileId, similarityScore);

            return ConvertToComparisonResultDto(comparisonEntity);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error during file comparison for files {FirstFileId} and {SecondFileId}",
                firstFileId, secondFileId);
            throw;
        }
    }

    public async Task<ComparisonResultDto?> RetrieveComparisonAsync(string firstFileId, string secondFileId)
    {
        try
        {
            if (!Guid.TryParse(firstFileId, out Guid firstGuid) ||
                !Guid.TryParse(secondFileId, out Guid secondGuid))
            {
                logger.LogError("Invalid GUID format for file IDs: {FirstFileId}, {SecondFileId}",
                    firstFileId, secondFileId);
                return null;
            }

            var comparisonData = await dbContext.ComparisonResults
                .Where(c => (c.FirstFileId == firstGuid && c.SecondFileId == secondGuid) ||
                           (c.FirstFileId == secondGuid && c.SecondFileId == firstGuid))
                .FirstOrDefaultAsync();

            return comparisonData != null ? ConvertToComparisonResultDto(comparisonData) : null;
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error getting comparison for files {FirstFileId} and {SecondFileId}",
                firstFileId, secondFileId);
            return null;
        }
    }

    public async Task<IEnumerable<ComparisonResultDto>> GetAllComparisonsAsync()
    {
        try
        {
            List<ComparisonResult> allComparisons = await dbContext.ComparisonResults
                .OrderByDescending(c => c.ComparisonDate)
                .ToListAsync();

            return allComparisons.Select(ConvertToComparisonResultDto);
        }
        catch (Exception generalEx)
        {
            logger.LogError(generalEx, "Error getting all comparisons");
            return Enumerable.Empty<ComparisonResultDto>();
        }
    }

    private static decimal ComputeSimilarity(string textContent1, string textContent2)
    {
        if (string.IsNullOrWhiteSpace(textContent1) && string.IsNullOrWhiteSpace(textContent2))
            return 100.0m;

        if (string.IsNullOrWhiteSpace(textContent1) || string.IsNullOrWhiteSpace(textContent2))
            return 0.0m;

        List<string> wordsList1 = ExtractWordsFromText(textContent1);
        List<string> wordsList2 = ExtractWordsFromText(textContent2);

        if (!wordsList1.Any() && !wordsList2.Any())
            return 100.0m;

        if (!wordsList1.Any() || !wordsList2.Any())
            return 0.0m;

        Dictionary<string, int> wordFrequency1 = wordsList1
            .GroupBy(w => w)
            .ToDictionary(g => g.Key, g => g.Count());

        Dictionary<string, int> wordFrequency2 = wordsList2
            .GroupBy(w => w)
            .ToDictionary(g => g.Key, g => g.Count());

        List<string> allUniqueWords = wordFrequency1.Keys
            .Union(wordFrequency2.Keys)
            .ToList();

        int[] vectorArray1 = allUniqueWords
            .Select(word => wordFrequency1.GetValueOrDefault(word, 0))
            .ToArray();

        int[] vectorArray2 = allUniqueWords
            .Select(word => wordFrequency2.GetValueOrDefault(word, 0))
            .ToArray();

        int dotProductResult = vectorArray1
            .Zip(vectorArray2, (a, b) => a * b)
            .Sum();

        double magnitudeValue1 = Math.Sqrt(vectorArray1.Sum(x => x * x));
        double magnitudeValue2 = Math.Sqrt(vectorArray2.Sum(x => x * x));

        if (magnitudeValue1 == 0 || magnitudeValue2 == 0)
            return 0.0m;

        double cosineResult = dotProductResult / (magnitudeValue1 * magnitudeValue2);
        return Math.Round((decimal)(cosineResult * 100), 2);
    }

    private static List<string> ExtractWordsFromText(string inputText)
    {
        return Regex.Matches(inputText.ToLowerInvariant(), @"\b[а-яёa-z]+\b")
            .Cast<Match>()
            .Select(match => match.Value)
            .Where(word => word.Length > 2)
            .ToList();
    }

    private static ComparisonResultDto ConvertToComparisonResultDto(ComparisonResult comparisonEntity)
    {
        return new ComparisonResultDto
        {
            Id = comparisonEntity.Id,
            FirstFileId = comparisonEntity.FirstFileId,
            SecondFileId = comparisonEntity.SecondFileId,
            SimilarityPercentage = comparisonEntity.SimilarityPercentage,
            IsPlagiarism = comparisonEntity.IsPlagiarism,
            ComparisonDate = comparisonEntity.ComparisonDate,
            AlgorithmUsed = comparisonEntity.AlgorithmUsed
        };
    }
}