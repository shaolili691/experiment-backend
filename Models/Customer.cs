using ExtendedNumerics;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Customer
{
  [Key]
  public int Id { get; set; }  // Customer 主键

  public string? CustomerName { get; set; }

  public string? Email { get; set; }
  public string? Phone { get; set; }

  public string? Attn { get; set; }
  // public string? Address { get; set; }
  public string? Building { get; set; }
  public string? Road { get; set; }
  public string? City { get; set; }
  public string? Country { get; set; }
  public string? Fax { get; set; }


}