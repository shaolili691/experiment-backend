public interface IBomImportStrategy
{
  Task<List<BomImportResult>> ParseAsync(Stream fileStream);
}
