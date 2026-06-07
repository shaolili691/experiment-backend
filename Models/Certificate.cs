using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Certificate
{
  [Key]
  [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
  public int Id { get; set; }

  [Required]
  [ForeignKey("Factory")]
  public int FactoryId { get; set; }

  [Required]
  [MaxLength(255)]
  public string Name { get; set; }

  [MaxLength(100)]
  public string? CertificateType { get; set; }

  [MaxLength(100)]
  public string? CertificateNumber { get; set; }

  public DateTime? IssueDate { get; set; }

  public DateTime? ExpiryDate { get; set; }

  [MaxLength(500)]
  public string? FilePath { get; set; }

  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

  public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

  // 导航属性
  public virtual Factory Factory { get; set; }
}