using System.Text.Json;
using System.IO;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class QmsDocumentController : ControllerBase
{
    private readonly IQmsDocumentService _service;
    private readonly IS3StorageService _storage;

    public QmsDocumentController(IQmsDocumentService service, IS3StorageService storage)
    {
        _service = service;
        _storage = storage;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllByPage([FromQuery] string? range, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
    {
        try
        {
            Dictionary<string, string>? filters = null;
            if (!string.IsNullOrEmpty(filter))
            {
                try
                {
                    filters = JsonSerializer.Deserialize<Dictionary<string, string>>(filter);
                }
                catch (JsonException)
                {
                    return BadRequest("Invalid filter format");
                }
            }

            int start = 0, end = perPage - 1;
            if (!string.IsNullOrEmpty(range))
            {
                var match = System.Text.RegularExpressions.Regex.Match(range, @"\[(\d+),(\d+)\]");
                if (match.Success)
                {
                    start = int.Parse(match.Groups[1].Value);
                    end = int.Parse(match.Groups[2].Value);
                }
            }

            int count = Math.Max(0, end - start + 1);
            var documents = await _service.GetAllDocumentsAsync();

            // 应用过滤器
            if (filters != null)
            {
                if (filters.ContainsKey("category"))
                {
                    documents = documents.Where(d => d.Category.Contains(filters["category"], StringComparison.OrdinalIgnoreCase));
                }
                if (filters.ContainsKey("status") && Enum.TryParse<QmsDocumentStatus>(filters["status"], out var status))
                {
                    documents = documents.Where(d => d.Status == status);
                }
                if (filters.ContainsKey("title"))
                {
                    documents = documents.Where(d => d.Title.Contains(filters["title"], StringComparison.OrdinalIgnoreCase));
                }
            }

            var totalCount = documents.Count();
            var page = documents.Skip(start).Take(count).ToList();

            var endIndex = page.Count > 0 ? start + page.Count - 1 : start - 1;
            Response.Headers["Content-Range"] = $"qmsdocuments {start}-{endIndex}/{totalCount}";
            Response.Headers["Access-Control-Expose-Headers"] = "Content-Range";

            return Ok(page);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var document = await _service.GetDocumentByIdAsync(id);
        if (document == null)
            return NotFound(new { message = $"Document with id {id} not found" });

        return Ok(document);
    }

    [HttpGet("number/{documentNumber}")]
    public async Task<IActionResult> GetByDocumentNumber(string documentNumber)
    {
        var document = await _service.GetDocumentByNumberAsync(documentNumber);
        if (document == null)
            return NotFound(new { message = $"Document with number {documentNumber} not found" });

        return Ok(document);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromForm] QmsDocumentCreateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var document = new QmsDocument
            {
                Id = Guid.NewGuid(),
                DocumentNumber = dto.DocumentNumber,
                Title = dto.Title,
                Description = dto.Description,
                Category = dto.Category,
                Status = dto.Status,
                CurrentVersion = dto.CurrentVersion,
                CreatedBy = dto.CreatedBy,
                UpdatedBy = dto.UpdatedBy,
                IsActive = dto.IsActive
            };

            // if (dto.File != null && dto.File.Length > 0)
            // {
            //     var safeName = Path.GetFileName(dto.File.FileName);
            //     var key = $"qms-documents/{document.Id}/draft/{Guid.NewGuid():N}_{safeName}";
            //     var contentType = string.IsNullOrWhiteSpace(dto.File.ContentType) ? "application/octet-stream" : dto.File.ContentType;

            //     await using var stream = dto.File.OpenReadStream();
            //     var upload = await _storage.UploadAsync(stream, key, contentType);
            //     document.DraftFileUrl = upload.Url;
            // }

            await _service.CreateDocumentAsync(document);
            return CreatedAtAction(nameof(GetById), new { id = document.Id }, document);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromForm] QmsDocumentUpdateDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (id != dto.Id)
            return BadRequest(new { message = "ID mismatch" });

        try
        {
            var existing = await _service.GetDocumentByIdAsync(id);
            if (existing == null)
                return NotFound(new { message = $"Document with id {id} not found" });

            var document = new QmsDocument
            {
                Id = dto.Id,
                DocumentNumber = dto.DocumentNumber,
                Title = dto.Title,
                Description = dto.Description,
                Category = dto.Category,
                Status = dto.Status,
                CurrentVersion = dto.CurrentVersion,
                CreatedAt = existing.CreatedAt,
                CreatedBy = existing.CreatedBy,
                UpdatedBy = dto.UpdatedBy,
                IsActive = dto.IsActive,
                DraftFileUrl = existing.DraftFileUrl
            };

            if (dto.File != null && dto.File.Length > 0)
            {
                var safeName = Path.GetFileName(dto.File.FileName);
                var key = $"qms-documents/{document.Id}/draft/{Guid.NewGuid():N}_{safeName}";
                var contentType = string.IsNullOrWhiteSpace(dto.File.ContentType) ? "application/octet-stream" : dto.File.ContentType;

                await using var stream = dto.File.OpenReadStream();
                var upload = await _storage.UploadAsync(stream, key, contentType);
                document.DraftFileUrl = upload.Url;
            }

            await _service.UpdateDocumentAsync(document);
            return Ok(document);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("{id}/draft-file")]
    public async Task<IActionResult> UploadDraftFile(Guid id, [FromForm] IFormFile file, [FromQuery] string? updatedBy = null)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded");

        try
        {
            var safeName = Path.GetFileName(file.FileName);
            var key = $"qms-documents/{id}/draft/{Guid.NewGuid():N}_{safeName}";
            var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;

            await using var stream = file.OpenReadStream();
            var upload = await _storage.UploadAsync(stream, key, contentType);

            var document = await _service.UpdateDraftFileAsync(id, upload.Url, updatedBy);
            return Ok(new { document.Id, document.DraftFileUrl });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _service.DeleteDocumentAsync(id);
            return Ok(new { message = "Document deleted successfully" });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }
}
