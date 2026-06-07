using Microsoft.EntityFrameworkCore;

public class QmsDocumentService : IQmsDocumentService
{
    private readonly IQmsDocumentRepository _repo;

    public QmsDocumentService(IQmsDocumentRepository repo) => _repo = repo;

    public async Task<IEnumerable<QmsDocument>> GetAllDocumentsAsync() => await _repo.GetAllAsync();

    public Task<QmsDocument?> GetDocumentByIdAsync(Guid id) => _repo.GetByIdAsync(id);

    public Task<QmsDocument?> GetDocumentByNumberAsync(string documentNumber) => _repo.GetByDocumentNumberAsync(documentNumber);

    public async Task CreateDocumentAsync(QmsDocument document)
    {
        document.CreatedAt = DateTime.UtcNow;
        await _repo.AddAsync(document);
        await _repo.SaveChangesAsync();
    }

    public async Task UpdateDocumentAsync(QmsDocument document)
    {
        document.UpdatedAt = DateTime.UtcNow;
        await _repo.UpdateAsync(document);
        await _repo.SaveChangesAsync();
    }

    public async Task DeleteDocumentAsync(Guid id)
    {
        var document = await _repo.GetByIdAsync(id);
        if (document == null)
            throw new InvalidOperationException($"Document with id {id} not found.");

        await _repo.DeleteAsync(document);
        await _repo.SaveChangesAsync();
    }

    public async Task<QmsDocument> UpdateDraftFileAsync(Guid id, string draftFileUrl, string? updatedBy = null)
    {
        var document = await _repo.GetByIdAsync(id);
        if (document == null)
            throw new InvalidOperationException($"Document with id {id} not found.");

        document.DraftFileUrl = draftFileUrl;
        document.UpdatedAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(updatedBy))
            document.UpdatedBy = updatedBy;

        await _repo.UpdateAsync(document);
        await _repo.SaveChangesAsync();

        return document;
    }
}
