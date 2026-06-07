using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Factory
{
  [Key]
  [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
  public int Id { get; set; }

  [Required]
  [ForeignKey("Supplier")]
  public int SupplierId { get; set; }

  [Required]
  [MaxLength(255)]
  public string Name { get; set; }

  [MaxLength(500)]
  public string Address { get; set; }

  [MaxLength(255)]
  public string? ContactPerson { get; set; }

  [MaxLength(50)]
  public string? Phone { get; set; }

  [MaxLength(255)]
  public string? Email { get; set; }

  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

  public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

  // 导航属性
  // public virtual Supplier Supplier { get; set; }
  public virtual List<Certificate> Certificates { get; set; }
}