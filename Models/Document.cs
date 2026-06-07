using System.ComponentModel.DataAnnotations;

public class Document
{
  [Key]
  public int Id { get; set; }
  public string? Building { get; set; } = string.Empty;
  public string? Road { get; set; } = string.Empty;
  public string? City { get; set; } = string.Empty;
  public string? Country { get; set; } = string.Empty;
  public string? CustomerName { get; set; } = string.Empty;
  public string? Email { get; set; } = string.Empty;
  public string? Phone { get; set; } = string.Empty;
  public string? Fax { get; set; } = string.Empty;
  public string? Attn { get; set; } = string.Empty;
  public DateTime FormDate { get; set; } = DateTime.UtcNow;
  public string ExporterInvoiceNumber { get; set; } = string.Empty;
  public string BuyerOrderNumber { get; set; } = string.Empty;
  public string ContractNumber { get; set; } = string.Empty;
  public string VesselName { get; set; } = string.Empty;
  public string FlightVoyageNumber { get; set; } = string.Empty;

  public string VesselVoyageNo { get; set; } = string.Empty;

  public string PortOfLoading { get; set; } = string.Empty;
  public string PortOfDischarge { get; set; } = string.Empty;
  public string FinalDestination { get; set; } = string.Empty;

  public string Incoterm { get; set; } = string.Empty;
  public string IncotermPlace { get; set; } = string.Empty;
  public string ContainerNumber { get; set; } = string.Empty;
  public string SealNumber { get; set; } = string.Empty;

  public string PrinterName { get; set; } = string.Empty;
  public string NumberLink { get; set; } = string.Empty;
  public DateTime ETD { get; set; } = DateTime.UtcNow;


  public DateTime ETA { get; set; } = DateTime.UtcNow;
  public decimal TotalNetAmount { get; set; }
  public decimal TotalToPay { get; set; }
  public decimal TotalCarton { get; set; }
  public decimal TotalNetWeight { get; set; }
  public decimal TotalGrossWeight { get; set; }
  public decimal TotalCube { get; set; }





  public string DocumentNumber { get; set; } = string.Empty;
  public string Status { get; set; } = "Draft";
  public string? Description { get; set; }
  public string? CreatedBy { get; set; }
  public string? Department { get; set; }
  public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

  // 一对多：Document → DocumentProduct
  public ICollection<DocumentProduct> Products { get; set; } = new List<DocumentProduct>();
  public int[] TemplateIds { get; set; } = new int[0];


  // 一对一：Document → DocumentCalculation


}