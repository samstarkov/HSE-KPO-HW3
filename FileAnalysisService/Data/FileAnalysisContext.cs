using Microsoft.EntityFrameworkCore;
using FileAnalysisService.Models;

namespace FileAnalysisService.Data;

public class FileAnalysisContext : DbContext
{
    public FileAnalysisContext(DbContextOptions<FileAnalysisContext> contextOptions) : base(contextOptions) { }

    public DbSet<AnalysisResult> AnalysisResults { get; set; }
    public DbSet<ComparisonResult> ComparisonResults { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("file_analysis");

        builder.Entity<AnalysisResult>(analysisEntity =>
        {
            analysisEntity.ToTable("analysis_results");
            analysisEntity.HasKey(e => e.Id);

            analysisEntity.Property(e => e.Id)
                .HasColumnName("id")
                .HasDefaultValueSql("gen_random_uuid()")
                .ValueGeneratedOnAdd();

            analysisEntity.Property(e => e.FileId)
                .HasColumnName("file_id")
                .IsRequired();

            analysisEntity.Property(e => e.ParagraphCount)
                .HasColumnName("paragraph_count")
                .HasDefaultValue(0);

            analysisEntity.Property(e => e.WordCount)
                .HasColumnName("word_count")
                .HasDefaultValue(0);

            analysisEntity.Property(e => e.CharacterCount)
                .HasColumnName("character_count")
                .HasDefaultValue(0);

            analysisEntity.Property(e => e.AnalysisDate)
                .HasColumnName("analysis_date")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAdd();
        });

        builder.Entity<ComparisonResult>(comparisonEntity =>
        {
            comparisonEntity.ToTable("comparison_results");
            comparisonEntity.HasKey(e => e.Id);

            comparisonEntity.Property(e => e.Id)
                .HasColumnName("id")
                .HasDefaultValueSql("gen_random_uuid()")
                .ValueGeneratedOnAdd();

            comparisonEntity.Property(e => e.FirstFileId)
                .HasColumnName("file_id_1")
                .IsRequired();

            comparisonEntity.Property(e => e.SecondFileId)
                .HasColumnName("file_id_2")
                .IsRequired();

            comparisonEntity.Property(e => e.SimilarityPercentage)
                .HasColumnName("similarity_percentage")
                .HasColumnType("decimal(5,2)");

            comparisonEntity.Property(e => e.IsPlagiarism)
                .HasColumnName("is_plagiarism")
                .HasDefaultValue(false);

            comparisonEntity.Property(e => e.ComparisonDate)
                .HasColumnName("comparison_date")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAdd();

            comparisonEntity.Property(e => e.AlgorithmUsed)
                .HasColumnName("algorithm_used")
                .HasMaxLength(50)
                .HasDefaultValue("cosine_similarity");
        });
    }
}