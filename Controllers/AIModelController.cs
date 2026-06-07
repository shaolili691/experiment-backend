using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class AIModelController : ControllerBase
{
    private readonly AppDbContext _context;

    public AIModelController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        try
        {
            var model = await _context.AIModels.FindAsync(id);
            if (model == null) return NotFound();
            return Ok(model);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Get AIModel failed", detail = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var models = await _context.AIModels.ToListAsync();
            return Ok(models);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Get AIModel list failed", detail = ex.Message });
        }
    }
}
