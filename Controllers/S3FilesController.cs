using Microsoft.AspNetCore.Mvc;
using System.IO;

[ApiController]
[Route("api/[controller]")]
public class S3FilesController : ControllerBase
{
    private readonly IS3StorageService _storage;

    public S3FilesController(IS3StorageService storage)
    {
        _storage = storage;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromQuery] string? prefix = null)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded");

        var safeName = Path.GetFileName(file.FileName);
        var keyPrefix = string.IsNullOrWhiteSpace(prefix) ? "uploads" : prefix.Trim().Trim('/');
        var key = $"{keyPrefix}/{Guid.NewGuid():N}_{safeName}";

        await using var stream = file.OpenReadStream();
        var result = await _storage.UploadAsync(stream, key, file.ContentType);

        return Ok(result);
    }

    [HttpGet("presign")]
    public async Task<IActionResult> GetPresignedUrl([FromQuery] string key, [FromQuery] int expiresMinutes = 30)
    {
        if (string.IsNullOrWhiteSpace(key))
            return BadRequest("Key is required");

        var url = await _storage.GetPreSignedUrlAsync(key, TimeSpan.FromMinutes(expiresMinutes));
        return Ok(new { url });
    }

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return BadRequest("Key is required");

        await _storage.DeleteAsync(key);
        return Ok(new { message = "Deleted" });
    }
}
