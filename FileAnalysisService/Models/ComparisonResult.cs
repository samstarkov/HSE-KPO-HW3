using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FileAnalysisService.Models;

public class ComparisonResult
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public Guid Id { get; set; }

    [Required]
    public Guid FirstFileId { get; set; }

    [Required]
    public Guid SecondFileId { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal SimilarityPercentage { get; set; }

    public bool IsPlagiarism { get; set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public DateTime ComparisonDate { get; set; }

    [MaxLength(50)]
    public string AlgorithmUsed { get; set; } = "cosine_similarity";
}