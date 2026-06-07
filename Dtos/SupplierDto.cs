public class SupplierDto
{
  public int Id { get; set; }
  public string Name { get; set; }
  public string EmailStatus { get; set; }

  public string Address { get; set; }
  public DateTime ExpiredDate { get; set; }
  public List<SupplierContactDto> Contacts { get; set; }
  public List<FactoryDto> Factories { get; set; }
}