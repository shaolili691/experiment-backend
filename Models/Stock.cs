// Models/Stock.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Stock
{
  public int Id { get; set; }

  public string? ProductId { get; set; }

  public decimal Quantity { get; set; }
  public string? Location { get; set; }


  [ForeignKey("ProductId")]
  public Material? Product { get; set; } // 导航属性


}