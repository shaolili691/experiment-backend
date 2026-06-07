using Microsoft.EntityFrameworkCore;

public class QmsDocumentRepository : IQmsDocumentRepository
{
    private readonly AppDbContext _db;

    public QmsDocumentRepository(AppDbContext db)
    {
        _db = db;
    }

    public IQueryable<QmsDocument> QmsDocuments => _db.QmsDocuments;

    public async Task<QmsDocument?> GetByIdAsync(Guid id)
    {
        return await _db.QmsDocuments
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.Id == id && d.IsActive);
    }

    public async Task<List<QmsDocument>> GetAllAsync()
    {
        return await _db.QmsDocuments
            .Where(d => d.IsActive)
            .AsNoTracking()
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
    }

    public async Task<QmsDocument?> GetByDocumentNumberAsync(string documentNumber)
    {
        return await _db.QmsDocuments
            .FirstOrDefaultAsync(d => d.DocumentNumber == documentNumber && d.IsActive);
    }

    public async Task AddAsync(QmsDocument document)
    {
        await _db.QmsDocuments.AddAsync(document);
    }

    public async Task UpdateAsync(QmsDocument document)
    {
        _db.QmsDocuments.Update(document);
    }

    public async Task DeleteAsync(QmsDocument document)
    {
        document.IsActive = false;
        _db.QmsDocuments.Update(document);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}
