using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

using Microsoft.IdentityModel.Tokens;
using Amazon.Runtime;
using Amazon.S3;
using Amazon;
using Microsoft.Extensions.Options;

using System.Text;
using BCrypt.Net;
using Quartz;
using Quartz.Impl;
using Quartz.Spi;
using System.Security.Cryptography;
// using Quartz.Extensions.DependencyInjection; // Removed: not needed, causes error

var builder = WebApplication.CreateBuilder(args);

// 连接数据库（MySQL 示例）
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))));

// var connectionString = Environment.GetEnvironmentVariable("DefaultConnection");

// builder.Services.AddDbContext<AppDbContext>(options =>
//     options.UseMySql(connectionString,
//         ServerVersion.AutoDetect(connectionString)));
// 注册策略实现
builder.Services.AddScoped<IBomImportStrategy, Template1BomImportStrategy>();
builder.Services.AddScoped<Template1BomImportStrategy>();
// 注册 Template2BomImportStrategy 策略实现
builder.Services.AddScoped<IBomImportStrategy, Template2BomImportStrategy>();
builder.Services.AddScoped<Template2BomImportStrategy>();
// 注册BomService
builder.Services.AddScoped<BomService>();
builder.Services.AddScoped<MaterialCalculationService>();
builder.Services.AddScoped<MaterialSyncService>();
builder.Services.AddScoped<InventorySyncService>();
builder.Services.AddScoped<BomSyncService>();
builder.Services.AddSingleton<InventorySyncHostedService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<InventorySyncHostedService>());
builder.Services.AddSingleton<BomSyncHostedService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<BomSyncHostedService>());
builder.Services.AddSingleton<MaterialSyncHostedService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<MaterialSyncHostedService>());
// Program.cs (.NET 6+)
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
//注册department
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();

// 如果使用 Role / Menu / ActionPermission 也是同样注册
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IMenuRepository, MenuRepository>();
builder.Services.AddScoped<IActionPermissionService, ActionPermissionService>();
builder.Services.AddScoped<IActionPermissionRepository, ActionPermissionRepository>();


builder.Services.AddScoped<IMaterialCostService, MaterialCostService>();
builder.Services.AddScoped<IMaterialCostRepository, MaterialCostRepository>();
builder.Services.AddScoped<IBomCostService, BomCostService>();
builder.Services.AddScoped<IBomCostRepository, BomCostRepository>();
builder.Services.AddScoped<IQmsDocumentService, QmsDocumentService>();
builder.Services.AddScoped<IQmsDocumentRepository, QmsDocumentRepository>();
builder.Services.AddScoped<ISpecificationService, SpecificationService>();
builder.Services.AddScoped<ISpecificationRepository, SpecificationRepository>();
builder.Services.Configure<S3Options>(builder.Configuration.GetSection("S3"));
builder.Services.AddSingleton<IAmazonS3>(sp =>
{
  var options = sp.GetRequiredService<IOptions<S3Options>>().Value;
  var config = new AmazonS3Config
  {
    RegionEndpoint = RegionEndpoint.GetBySystemName(options.Region)
  };

  if (!string.IsNullOrWhiteSpace(options.ServiceUrl))
  {
    config.ServiceURL = options.ServiceUrl;
    config.ForcePathStyle = options.UsePathStyle;
  }

  if (!string.IsNullOrWhiteSpace(options.AccessKeyId) && !string.IsNullOrWhiteSpace(options.SecretAccessKey))
  {
    var credentials = new BasicAWSCredentials(options.AccessKeyId, options.SecretAccessKey);
    return new AmazonS3Client(credentials, config);
  }

  return new AmazonS3Client(config);
});
builder.Services.AddScoped<IS3StorageService, S3StorageService>();
builder.Services.AddScoped<ICopilotService, CopilotService>();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
      options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
      options.JsonSerializerOptions.WriteIndented = true; // 可选，美化 JSON
    });

// builder.Services.AddCors(options =>
// {
//   options.AddPolicy("AllowAll", policy =>
//       policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
// });
builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowFrontend", policy =>
      policy.WithOrigins("http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod()); // 不要加 AllowCredentials()
});
builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowReactDev", builder =>
  {
    builder.WithOrigins("http://localhost:3000")
             .AllowAnyHeader()
             .AllowAnyMethod().AllowCredentials();
  });
});



// 添加 CORS 策略
builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowAll", policy =>
  {
    policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
  });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAutoMapper(typeof(MappingProfile)); // 如果 MappingProfile 在其他类中，传入 typeof(MappingProfile)
builder.Services.AddQuartz(q =>
{
  var jobKey = new JobKey("ExpiringSupplierEmailJob");
  q.AddJob<ExpiringSupplierEmailJob>(opts => opts.WithIdentity(jobKey));
  q.AddTrigger(opts => opts
      .ForJob(jobKey)
      .WithIdentity("ExpiringSupplierEmailJob-trigger")
      .WithCronSchedule("0 0 8 * * ?")); // 每天8点

  // 注册 GetMaterailsJob
  var materialJobKey = new JobKey("GetMaterailsJob");
  q.AddJob<GetMaterailsJob>(opts => opts.WithIdentity(materialJobKey));
  q.AddTrigger(opts => opts
      .ForJob(materialJobKey)
      .WithIdentity("GetMaterailsJob-trigger")
      .WithCronSchedule("0 30 5 * * ?")); // 每天凌晨6点

  // 注册 GetMaterailsJob
  var bomJobKey = new JobKey("GetBOMsJob");
  q.AddJob<GetBOMsJob>(opts => opts.WithIdentity(bomJobKey));
  q.AddTrigger(opts => opts
      .ForJob(bomJobKey)
      .WithIdentity("GetBOMsJob-trigger")
      .WithCronSchedule("0 0 6 * * ?")); // 每天凌晨6点

  // 注册 GetMaterailsJob
  var inventoryJobKey = new JobKey("GetInventoryJob");
  q.AddJob<GetInventoryJob>(opts => opts.WithIdentity(inventoryJobKey));
  q.AddTrigger(opts => opts
      .ForJob(inventoryJobKey)
      .WithIdentity("GetInventoryjob-trigger")
      .WithCronSchedule("0 0 7 * * ?")); // 每天凌晨7点

});

// 读取 JWT 配置，提供默认值防止 null
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "dev-issuer";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "dev-audience";
var jwtKey = SapConfig.JwtKey;

// 添加身份验证服务
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
      // 如果 Key 为空，抛出异常并提示
      if (string.IsNullOrWhiteSpace(jwtKey))
        throw new Exception("JWT Key is not configured. Please set Jwt:Key in appsettings or environment variables.");

      options.TokenValidationParameters = new TokenValidationParameters
      {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
      };
    });

// 动态策略生成方式：使用自定义 PolicyProvider
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();


var app = builder.Build();
app.Lifetime.ApplicationStarted.Register(async () =>
{
  using var scope = app.Services.CreateScope();
  var scheduler = scope.ServiceProvider.GetRequiredService<ISchedulerFactory>();
  var sched = await scheduler.GetScheduler();

  if (!sched.IsStarted)
  {
    await sched.Start();  // 确保 Scheduler 已经启动
  }

  // await sched.TriggerJob(new JobKey("ExpiringSupplierEmailJob"));  // 触发 Job
  // await sched.TriggerJob(new JobKey("GetMaterailsJob"));  // 触发 Job
  // await sched.TriggerJob(new JobKey("GetBOMsJob"));  // 触发 Job
});

app.UseSwagger();
app.UseSwaggerUI();

// app.UseCors("AllowFrontend");
// app.UseCors("AllowAll");
app.UseCors("AllowReactDev");


app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();


using (var scope = app.Services.CreateScope())
{
  var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
  db.Database.EnsureCreated(); // 自动创建数据库（如果还未创建）
                               // var Username = Environment.GetEnvironmentVariable("SAP_USER") ?? "";
                               // var Password = Environment.GetEnvironmentVariable("SAP_PASS") ?? "";
  string ComputeSha256(string input)
  {
    using var sha256 = SHA256.Create();
    var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
    return BitConverter.ToString(bytes).Replace("-", "").ToLower();
  }

  var Username = app.Configuration["SapConfig:Username"];
  var Password = app.Configuration["SapConfig:Password"];

  if (!string.IsNullOrEmpty(Username) && !string.IsNullOrEmpty(Password) && !db.Users.Any(u => u.Username == Username))
  {
    // 先做 SHA-256
    var passwordSha256 = ComputeSha256(Password);

    // 再用 BCrypt 加密
    var passwordHash = BCrypt.Net.BCrypt.HashPassword(passwordSha256);

    var adminUser = new AppUser
    {
      Username = Username,
      PasswordHash = passwordHash,
      IsActive = true,

    };

    db.Users.Add(adminUser);
    db.SaveChanges();
  }
}
// 运行应用
app.Run();