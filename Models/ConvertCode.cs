public class ConvertCode
{
  public int Id { get; set; }
  public int SpecificationId { get; set; }
  public Specification? Specification { get; set; }
  public string Prompt  { get; set; } = "";
  public string AiMode   { get; set; } = "";
  public string ConvertedCode { get; set; } = "";
  public int CodeType { get; set; } = 1; // 1 = Gherkin, 2 = Playwright
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}