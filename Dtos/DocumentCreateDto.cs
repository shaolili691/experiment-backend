public class DocumentCreateDto
{
  public string ContainerNumber { get; set; }
  public string SealNumber { get; set; }
  public string CustomerName { get; set; }
  public DateTime? FormDate { get; set; }
  public string Address { get; set; }
  public string Email { get; set; }
  public string Phone { get; set; }
  public string Fax { get; set; }
  public string Attn { get; set; }
  public string ExporterInvoiceNumber { get; set; }
  public string PortOfLoading { get; set; }
  public string PortOfDischarge { get; set; }
  public string FinalDestination { get; set; }
  public string BuyerOrderNumber { get; set; }
  public string ContractNumber { get; set; }
  public string FlightVoyageNumber { get; set; }
  public string Incoterm { get; set; }
  public string IncotermPlace { get; set; }
  public DateTime? ETA { get; set; }
  public DateTime? ETD { get; set; }

  public decimal TotalAmount { get; set; }
  public List<int> TemplateIds { get; set; } = new List<int>();
  public List<DocumentProductDto> Products { get; set; } = new List<DocumentProductDto>();
}