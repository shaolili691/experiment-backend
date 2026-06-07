public interface IQmsDocumentService
{
    Task<IEnumerable<QmsDocument>> GetAllDocumentsAsync();

    Task<QmsDocument?> GetDocumentByIdAsync(Guid id);

    Task<QmsDocument?> GetDocumentByNumberAsync(string documentNumber);

    Task CreateDocumentAsync(QmsDocument document);

    Task UpdateDocumentAsync(QmsDocument document);

    Task DeleteDocumentAsync(Guid id);

    Task<QmsDocument> UpdateDraftFileAsync(Guid id, string draftFileUrl, string? updatedBy = null);
}
