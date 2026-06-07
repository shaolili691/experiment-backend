using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class ConvertCodeController : ControllerBase
{
    private readonly ICopilotService _copilotService;
    private readonly AppDbContext _context;

    public ConvertCodeController(ICopilotService copilotService, AppDbContext context)
    {
        _copilotService = copilotService;
        _context = context;
    }

    [HttpPost("ai")]
    public async Task<IActionResult> ConvertCode([FromBody] ConvertCodeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IModel))
            return BadRequest("IModel cannot be empty.");
        if (string.IsNullOrWhiteSpace(request.CustomPrompt))
            return BadRequest("CustomPrompt cannot be empty.");
        if (string.IsNullOrWhiteSpace(request.SourceCode))
            return BadRequest("SourceCode cannot be empty.");

        try
        {
            Console.WriteLine($"[ConvertCode] Starting AI conversion with model: {request.IModel}");
            var startTime = DateTime.UtcNow;
            
            var result = await _copilotService.CallLMApiAsync(request.IModel, request.CustomPrompt, request.SourceCode);
            
            var elapsed = DateTime.UtcNow - startTime;
            Console.WriteLine($"[ConvertCode] Completed in {elapsed.TotalSeconds:F2}s");

            return Ok(new ConvertCodeResponse
            {
                ConvertedCode = result
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ConvertCode Error] {ex.GetType().Name}: {ex.Message}");
            Console.WriteLine($"[ConvertCode StackTrace] {ex.StackTrace}");
            return StatusCode(500, new { message = "ConvertCode failed", detail = ex.Message, type = ex.GetType().Name });
        }
    }

    [HttpPost("save")]
    public async Task<IActionResult> SaveConvertCode([FromBody] ConvertCodeSaveRequest request)
    {
        if (request.SpecificationId <= 0)
            return BadRequest("SpecificationId must be a valid positive integer.");
        if (string.IsNullOrWhiteSpace(request.GherkinCode))
            return BadRequest("GherkinCode cannot be empty.");

        try
        {
            var specification = await _context.Specifications.FindAsync(request.SpecificationId);
            if (specification == null)
                return BadRequest($"Specification {request.SpecificationId} not found.");

            var record = new ConvertCode
            {
                SpecificationId = request.SpecificationId,
                Prompt = request.Prompt ?? "",
                AiMode = request.AiMode ?? "",
                ConvertedCode = request.GherkinCode,
                CodeType = request.CodeType,
                CreatedAt = DateTime.UtcNow
            };

            _context.ConvertCodes.Add(record);
            await _context.SaveChangesAsync();

            return Ok(new { id = record.Id });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "SaveConvertCode failed", detail = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        try
        {
            var record = await _context.ConvertCodes.FindAsync(id);
            if (record == null) return NotFound();
            return Ok(record);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Get ConvertCode failed", detail = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? specificationId, [FromQuery] string? aiMode, [FromQuery] string? prompt)
    {
        try
        {
            var query = _context.ConvertCodes.AsQueryable();

            if (specificationId.HasValue)
                query = query.Where(x => x.SpecificationId == specificationId.Value);

            if (!string.IsNullOrWhiteSpace(aiMode))
                query = query.Where(x => x.AiMode == aiMode);

            if (!string.IsNullOrWhiteSpace(prompt))
                query = query.Where(x => x.Prompt != null && x.Prompt.Contains(prompt));

            var records = await query.ToListAsync();
            return Ok(records);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Get ConvertCode list failed", detail = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] ConvertCodeSaveRequest request)
    {
        if (request.SpecificationId <= 0)
            return BadRequest("SpecificationId must be a valid positive integer.");
        if (string.IsNullOrWhiteSpace(request.GherkinCode))
            return BadRequest("GherkinCode cannot be empty.");

        try
        {
            var record = await _context.ConvertCodes.FindAsync(id);
            if (record == null) return NotFound();

            var specification = await _context.Specifications.FindAsync(request.SpecificationId);
            if (specification == null)
                return BadRequest($"Specification {request.SpecificationId} not found.");

            record.SpecificationId = request.SpecificationId;
            record.Prompt = request.Prompt ?? "";
            record.AiMode = request.AiMode ?? "";
            record.ConvertedCode = request.GherkinCode;
            record.CodeType = request.CodeType;

            await _context.SaveChangesAsync();
            return Ok();
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Update ConvertCode failed", detail = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var record = await _context.ConvertCodes.FindAsync(id);
            if (record == null) return NotFound();

            _context.ConvertCodes.Remove(record);
            await _context.SaveChangesAsync();
            return Ok();
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Delete ConvertCode failed", detail = ex.Message });
        }
    }
}