// Data/AppDbContext.cs
using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
  public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

  public DbSet<Material> Materials => Set<Material>();
  public DbSet<Product> Products => Set<Product>();
  public DbSet<Customer> Customers => Set<Customer>();
  public DbSet<MaterialUnitConversion> MaterialUnitConversions => Set<MaterialUnitConversion>();
  public DbSet<Stock> Stocks => Set<Stock>();
  public DbSet<Supplier> Suppliers => Set<Supplier>();
  public DbSet<SupplierContact> SupplierContacts => Set<SupplierContact>();
  public DbSet<Factory> Factories => Set<Factory>();
  public DbSet<Certificate> Certificates => Set<Certificate>();
  public DbSet<BOM> BOMs => Set<BOM>();
  public DbSet<BOMItem> BOMItems => Set<BOMItem>();
  public DbSet<AppUser> Users => Set<AppUser>();
  public DbSet<Department> Departments => Set<Department>();
  public DbSet<Role> Roles => Set<Role>();
  public DbSet<Menu> Menus => Set<Menu>();
  public DbSet<ActionPermission> Actions => Set<ActionPermission>();
  public DbSet<UserRole> UserRoles => Set<UserRole>();
  public DbSet<RoleMenu> RoleMenus => Set<RoleMenu>();
  public DbSet<RoleAction> RoleActions => Set<RoleAction>();
  public DbSet<Document> Documents => Set<Document>();
  public DbSet<DocumentProduct> DocumentProducts => Set<DocumentProduct>();
  public DbSet<MaterialCost> MaterialCosts => Set<MaterialCost>();
  public DbSet<BomCost> BomCosts => Set<BomCost>();

  public DbSet<QmsDocument> QmsDocuments => Set<QmsDocument>();
  public DbSet<QmsDocumentVersion> QmsDocumentVersions => Set<QmsDocumentVersion>();
  public DbSet<QmsDocumentApproval> QmsDocumentApprovals => Set<QmsDocumentApproval>();
  public DbSet<QmsDocumentNumberRule> QmsDocumentNumberRules => Set<QmsDocumentNumberRule>();
  public DbSet<ConvertCode> ConvertCodes => Set<ConvertCode>();
  public DbSet<Specification> Specifications => Set<Specification>();
  public DbSet<AIModel> AIModels => Set<AIModel>();
  public DbSet<Schema> Schemas => Set<Schema>();
  public DbSet<Gherkins> Gherkins => Set<Gherkins>();
  public DbSet<Schema_gherkins> SchemaGherkins => Set<Schema_gherkins>();
  public DbSet<PlaywrightStatsRun> PlaywrightStatsRuns => Set<PlaywrightStatsRun>();
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {

    modelBuilder.Entity<UserRole>().HasKey(ur => new { ur.UserId, ur.RoleId });
    modelBuilder.Entity<RoleMenu>().HasKey(rm => new { rm.RoleId, rm.MenuId });
    modelBuilder.Entity<RoleAction>().HasKey(ra => new { ra.RoleId, ra.ActionId });

    modelBuilder.Entity<Menu>()
      .HasOne(m => m.Parent)
      .WithMany(m => m.Children)
      .HasForeignKey(m => m.ParentId)
      .OnDelete(DeleteBehavior.SetNull);

    // configure relationships
    modelBuilder.Entity<UserRole>()
      .HasOne(ur => ur.User)
      .WithMany(u => u.UserRoles)
      .HasForeignKey(ur => ur.UserId);
    modelBuilder.Entity<UserRole>()
      .HasOne(ur => ur.Role)
      .WithMany(r => r.UserRoles)
      .HasForeignKey(ur => ur.RoleId);

    modelBuilder.Entity<AppUser>()
      .HasOne(u => u.Department)
      .WithMany()
      .HasForeignKey(u => u.DepartmentId)
      .OnDelete(DeleteBehavior.Restrict);

    modelBuilder.Entity<AppUser>()
      .HasOne(u => u.Role)
      .WithMany()
      .HasForeignKey(u => u.RoleId)
      .OnDelete(DeleteBehavior.Restrict);

    modelBuilder.Entity<RoleMenu>()
      .HasOne(rm => rm.Role)
      .WithMany(r => r.RoleMenus)
      .HasForeignKey(rm => rm.RoleId);
    modelBuilder.Entity<RoleMenu>()
      .HasOne(rm => rm.Menu)
      .WithMany(m => m.RoleMenus)
      .HasForeignKey(rm => rm.MenuId);

    modelBuilder.Entity<RoleAction>()
      .HasOne(ra => ra.Role)
      .WithMany(r => r.RoleActions)
      .HasForeignKey(ra => ra.RoleId);
    modelBuilder.Entity<RoleAction>()
      .HasOne(ra => ra.ActionPermission)
      .WithMany(a => a.RoleActions)
      .HasForeignKey(ra => ra.ActionId);

    modelBuilder.Entity<BOM>()
        .HasOne(b => b.Product)
        .WithMany() // 如果 Material 中没有 BOM 列表，就用 WithMany()
        .HasForeignKey(b => b.ProductId)
        .HasPrincipalKey(m => m.ProductId); // 指定主表字段不是 Id，而是 ProductId

    modelBuilder.Entity<Product>()
        .HasOne(p => p.MaterialProduct)
        .WithMany() // 如果 Material 中没有 Product 列表，就用 WithMany()
        .HasForeignKey(p => p.ProductId)
        .HasPrincipalKey(m => m.ProductId); // 指定主表字段不是 Id，而是 ProductId


    modelBuilder.Entity<MaterialCost>()
        .HasOne(mc => mc.MaterialProduct)
        .WithMany() // 如果 Material 中没有 Product 列表，就用 WithMany()
        .HasForeignKey(mc => mc.ProductId)
        .HasPrincipalKey(m => m.ProductId); // 指定主表字段不是 Id，而是 ProductId

    modelBuilder.Entity<BomCost>()
            .HasOne(bc => bc.MaterialProduct)
            .WithMany() // 如果 Material 中没有 Product 列表，就用 WithMany()
            .HasForeignKey(bc => bc.ProductId)
            .HasPrincipalKey(m => m.ProductId); // 指定主表字段不是 Id，而是 ProductId


    modelBuilder.Entity<DocumentProduct>()
        .HasOne(dp => dp.Document)
        .WithMany(d => d.Products)
        .HasForeignKey(dp => dp.DocumentId)
        .OnDelete(DeleteBehavior.Cascade);
    modelBuilder.Entity<Document>(entity =>
       {
         // 配置 TemplateIds 数组字段
         entity.Property(e => e.TemplateIds)
            .HasConversion(
                v => string.Join(',', v), // 保存到数据库时转换为逗号分隔的字符串
                v => string.IsNullOrEmpty(v) ? new int[0] : v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray() // 从数据库读取时转换回数组
            )
            .HasColumnType("TEXT"); // 或者 "NVARCHAR(MAX)" for SQL Server

         // 其他实体配置...
       });

    modelBuilder.Entity<BOMItem>()
     .HasOne(b => b.Material)
     .WithMany()
     .HasForeignKey(b => b.ProductId)
     .HasPrincipalKey(m => m.ProductId)
     .OnDelete(DeleteBehavior.Restrict); // 明确指定为 Restrict;

    modelBuilder.Entity<SimpleSalesOrder>()
    .HasOne(s => s.Product)
    .WithMany()
    .HasForeignKey(s => s.ProductId)
    .HasPrincipalKey(m => m.ProductId)
    .OnDelete(DeleteBehavior.Restrict); // 删除 Material 时，限制删除


    modelBuilder.Entity<Stock>()
    .HasOne(s => s.Product)
    .WithMany()
    .HasForeignKey(s => s.ProductId)
    .HasPrincipalKey(m => m.ProductId)
    .OnDelete(DeleteBehavior.Restrict); // 删除 Material 时，限制删除

    modelBuilder.Entity<Supplier>()
        .HasMany(s => s.Contacts)
        .WithOne()
        .HasForeignKey(c => c.SupplierId)
        .OnDelete(DeleteBehavior.Cascade);

    modelBuilder.Entity<ConvertCode>()
        .HasOne(c => c.Specification)
        .WithMany()
        .HasForeignKey(c => c.SpecificationId)
        .OnDelete(DeleteBehavior.Restrict);

    modelBuilder.Entity<Schema_gherkins>()
        .HasIndex(sg => new { sg.Id, sg.specification_id, sg.convertedcodes_id })
        .IsUnique();

    base.OnModelCreating(modelBuilder);


  }
  public DbSet<SimpleSalesOrder> SimpleSalesOrders { get; set; }


}
