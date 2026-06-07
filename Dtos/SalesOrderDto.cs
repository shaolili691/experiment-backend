public class SalesOrderDto
{
  public long OrderID { get; set; }
  public string OrderNumber { get; set; }
  public DateTime OrderDate { get; set; }

  public int CustomerID { get; set; }
  public string CustomerName { get; set; }

  public int SalesPersonID { get; set; }
  public string SalesPersonName { get; set; }

  public decimal TotalAmount { get; set; }
  public decimal TaxAmount { get; set; }
  public decimal TotalWithTax { get; set; }

  public string Status { get; set; } // 可以用字符串直接接 SAP 返回值
  public string PaymentStatus { get; set; }

  public string Remarks { get; set; }
  public DateTime CreatedAt { get; set; }
  public DateTime UpdatedAt { get; set; }
}