public interface IQmsDocumentRepository
{
    Task<QmsDocument?> GetByIdAsync(Guid id);

    Task<List<QmsDocument>> GetAllAsync();

    Task<QmsDocument?> GetByDocumentNumberAsync(string documentNumber);

    Task AddAsync(QmsDocument document);

    Task UpdateAsync(QmsDocument document);

    Task DeleteAsync(QmsDocument document);

    Task SaveChangesAsync();

    IQueryable<QmsDocument> QmsDocuments { get; }
}
