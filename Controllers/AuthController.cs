// Controllers/AuthController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
  private readonly IConfiguration _config;
  private readonly AppDbContext _context;

  public AuthController(IConfiguration config, AppDbContext context)
  {
    _config = config;
    _context = context;
  }

  [HttpPost("login")]
  public async Task<IActionResult> Login([FromBody] LoginRequest request)
  {
    // 1. 从数据库查用户
    var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
    if (user == null)
    {
      // return Unauthorized("用户名或密码错误");
      return Unauthorized(new
    {
        message = "用户名或密码错误",
        errorCode = "INVALID_CREDENTIALS"
    });
    }

    // 2. 验证密码 (用 BCrypt 验证哈希)
    bool validPassword = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
    if (!validPassword)
    {
      return Unauthorized(new
      {
        message = "用户名或密码错误",
        errorCode = "INVALID_CREDENTIALS"
      });
    }

    // 3. 检查用户状态
    if (!user.IsActive)
{
    return StatusCode(403, new
    {
        message = "该用户已被禁用，无法登录",
        errorCode = "USER_DISABLED"
    });
}

    // 4. 创建 Claims（可以根据需求加入角色、权限）
    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim("roleId", user.RoleId?.ToString() ?? "")
    };
    var jwtKey = SapConfig.JwtKey;
    var jwtIssuer = _config["Jwt:Issuer"] ?? "dev-issuer";
    var jwtAudience = _config["Jwt:Audience"] ?? "dev-audience";
    // 5. 生成 JWT Token
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtAudience,
        claims: claims,
        expires: DateTime.Now.AddHours(2),
        signingCredentials: creds
    );

    // 6. 返回 Token
    return Ok(new LoginResponse
    {
      Token = new JwtSecurityTokenHandler().WriteToken(token)
    });

  }
  

  [HttpGet("current-user-id")]
  public IActionResult GetCurrentUserId()
  {
    var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "sub");
    if (userIdClaim == null)
    {
      return Unauthorized("未找到用户ID");
    }
    return Ok(new { UserId = userIdClaim.Value });
  }

  [HttpGet("current-role-id")]
  public IActionResult GetCurrentRoleId()
  {
    var roleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "roleId");
    if (roleIdClaim == null || string.IsNullOrEmpty(roleIdClaim.Value))
    {
      return Unauthorized("未找到角色ID");
    }
    return Ok(new { RoleId = roleIdClaim.Value });
  }
}
