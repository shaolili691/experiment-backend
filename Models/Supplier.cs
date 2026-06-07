using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Supplier
{
  [Key]
  [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
  public int Id { get; set; } // 主键，自增

  [Required]
  [StringLength(100)]
  public string Name { get; set; } // 供应商名称


  public List<SupplierContact> Contacts { get; set; }
  public List<Factory> Factories { get; set; } // Add this navigation property
  public List<Certificate> Certificates { get; set; } // Add this navigation property
  public EmailStatus EmailStatus { get; set; } = EmailStatus.NotSent; // 邮件发送状态
  [StringLength(200)]
  public string Address { get; set; } // 地址
  [Required]
  public DateTime ExpiredDate { get; set; } // 证书到期日期
  public DateTime CreatedAt { get; set; } = DateTime.Now; // 创建时间
  [Required]
  [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
  public DateTime UpdatedAt { get; set; } // 更新时间，默认当前时间，自动更新
}