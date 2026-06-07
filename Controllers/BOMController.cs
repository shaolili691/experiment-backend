// Controllers/BOMController.cs
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class BOMController : ControllerBase
{
  private readonly AppDbContext _context;
  private readonly BomService _bomService;

  public BOMController(AppDbContext context, BomService bomService)
  {
    _context = context;
    _bomService = bomService;

  }

  [Authorize]
  [HttpGet]
  public IActionResult GetAll([FromQuery] string? range, [FromQuery] string? filter = null)
  {
    var query = _context.BOMs.AsQueryable();
    // 解析 filter 参数
    string? productId = null;
    if (!string.IsNullOrEmpty(filter))
    {
      var filterDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(filter);
      if (filterDict != null && filterDict.TryGetValue("productId", out var productIdElem) && productIdElem.ValueKind == JsonValueKind.String)
      {
        productId = productIdElem.GetString();
      }
    }
    // 支持 productId 过滤
    if (!string.IsNullOrEmpty(productId))
    {
      query = query.Where(b => b.ProductId == productId ||
        _context.Materials.Any(m => m.ProductId == b.ProductId && m.Name.Contains(productId)));
    }
    query = query.Include(b => b.Items);
    // 按 productId 排序
    query = query.OrderBy(b => b.ProductId);

    int start = 0, end = 9;
    if (!string.IsNullOrEmpty(range))
    {
      var match = System.Text.RegularExpressions.Regex.Match(range, @"\[(\d+),(\d+)\]");
      if (match.Success)
      {
        start = int.Parse(match.Groups[1].Value);
        end = int.Parse(match.Groups[2].Value);
      }
    }
    int count = end - start + 1;
    var totalCount = query.Count();
    var boms = query.Skip(start)
        .Take(count)
        .Select(b => new BOMDto
        {
          Id = b.Id,
          ProductId = b.ProductId,
          Version = b.Version,
          BlendSize = b.BlendSize,
          LossRate = b.LossRate,
          CreatedAt = b.CreatedAt,
          Product = _context.Materials
                .Where(m => m.ProductId == b.ProductId)
                .Select(m => new MaterialDto
                {
                  Id = m.Id,
                  ProductId = m.ProductId,
                  Name = m.Name,
                  Type = m.Type,
                  Unit = m.Unit
                })
                .FirstOrDefault(),
          Items = b.Items == null ? null : b.Items.Select(item => new BOMItemDto
          {
            Id = item.Id,
            BOMId = item.BOMId,
            ProductId = item.ProductId,
            Quantity = item.Quantity ?? 0,
            Material = _context.Materials
                  .Where(m => m.ProductId == item.ProductId)
                  .Select(m => new MaterialDto
                  {
                    Id = m.Id,
                    ProductId = m.ProductId,
                    Name = m.Name,
                    Type = m.Type,
                    Unit = m.Unit
                  })
                  .FirstOrDefault()
          }).ToList()
        }).ToList();


    Response.Headers.Append("Content-Range", $"materials {start}-{start + boms.Count - 1}/{totalCount}");
    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(boms);
  }

  [Authorize]
  [HttpGet("getFinishedGoodsSelectInput")]
  public IActionResult GetFinishedGoodsSelectInput([FromQuery] string filter,
      [FromQuery] string? range,
      [FromQuery] string? sort)
  {
    // 支持 filter 中值为 string 或 array
    var filterDict = string.IsNullOrEmpty(filter)
        ? new Dictionary<string, JsonElement>()
        : JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(filter) ?? new Dictionary<string, JsonElement>();


    var rangeArray = string.IsNullOrEmpty(range)
        ? new int[] { 0, 9 }
        : JsonSerializer.Deserialize<int[]>(range);


    var sortArray = string.IsNullOrEmpty(sort)
        ? new string[] { "productId", "ASC" }
        : JsonSerializer.Deserialize<string[]>(sort);
    // 应用 filter
    if (!filterDict.TryGetValue("type", out var typeElem))
      return BadRequest("type 参数不能为空");

    string[] typeValues;
    if (typeElem.ValueKind == JsonValueKind.Array)
      typeValues = typeElem.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToArray();
    else if (typeElem.ValueKind == JsonValueKind.String)
      typeValues = (typeElem.GetString() ?? string.Empty).Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    else
      return BadRequest("type 参数格式错误");

    // 解析 productId（finished product ids），支持数组或字符串（逗号分隔）
    var finishedProductIds = new List<string>();
    if (filterDict.TryGetValue("productIds", out var pidElem))
    {
      if (pidElem.ValueKind == JsonValueKind.Array)
      {
        foreach (var e in pidElem.EnumerateArray())
        {
          if (e.ValueKind == JsonValueKind.String)
          {
            var s = e.GetString();
            if (!string.IsNullOrWhiteSpace(s)) finishedProductIds.Add(s.Trim());
          }
          else if (e.ValueKind == JsonValueKind.Number)
          {
            finishedProductIds.Add(e.GetRawText());
          }
        }
      }
      else if (pidElem.ValueKind == JsonValueKind.String)
      {
        var s = pidElem.GetString();
        if (!string.IsNullOrWhiteSpace(s))
        {
          finishedProductIds = s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                .Select(x => x.Trim())
                                .Where(x => !string.IsNullOrEmpty(x))
                                .ToList();
        }
      }
    }
    var materialsQuery = _context.Materials.AsQueryable();
    materialsQuery = materialsQuery.Where(m => typeValues.Contains(m.Type));

    // 如果提供了 finished productIds，则根据 BOMItems 找出这些 finished product 下的原材料 productIds，并只返回这些原材料
    if (finishedProductIds.Any())
    {
      // 找到对应的 BOM id 集合
      var bomIdsQuery = _context.BOMs
        .Where(b => finishedProductIds.Contains(b.ProductId))
        .Select(b => b.Id);

      // 从 BOMItems 中选出属于这些 BOM 的物料 productId（去重）
      var relatedMaterialProductIdsQuery = _context.BOMItems
        .Where(i => bomIdsQuery.Contains(i.BOMId))
        .Select(i => i.ProductId)
        .Distinct();

      // 进一步限制 materialsQuery 只包含这些相关物料
      materialsQuery = materialsQuery.Where(m => relatedMaterialProductIdsQuery.Contains(m.ProductId));
    }
    var materials = materialsQuery
      .Select(m => new MaterialDto
      {
        Id = m.Id,
        ProductId = m.ProductId,
        Name = m.Name,
        Type = m.Type,
        Unit = m.Unit
      })
      .ToList();

    // 应用分页
    if (rangeArray == null || rangeArray.Length < 2)
      return BadRequest("range 参数无效");

    int start = rangeArray[0];
    int end = rangeArray[1];
    int limit = end - start + 1;

    // 3. 返回数据并带 Content-Range
    Response.Headers.Append("Content-Range", $"materials {(1 - 1) * 10000}-{(1 - 1) * 10000 + materials.Count - 1}/{materials.Count}");

    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(materials);
  }

  [Authorize]
  [HttpGet("getFinishedGoodsSelectInputNew")]
  public IActionResult GetFinishedGoodsSelectInputNew([FromQuery] string filter,
        [FromQuery] string? range,
        [FromQuery] string? sort)
  {
    // 1. 解析参数
    var filterDict = string.IsNullOrEmpty(filter)
        ? new Dictionary<string, string>()
        : JsonSerializer.Deserialize<Dictionary<string, string>>(filter);

    var rangeArray = string.IsNullOrEmpty(range)
        ? new int[] { 0, 9 }
        : JsonSerializer.Deserialize<int[]>(range);


    var sortArray = string.IsNullOrEmpty(sort)
        ? new string[] { "productId", "ASC" }
        : JsonSerializer.Deserialize<string[]>(sort);
    // 应用 filter
    string type = string.Empty;
    if (filterDict != null && filterDict.ContainsKey("type"))
    {
      type = filterDict["type"];
    }
    if (string.IsNullOrWhiteSpace(type))
      return BadRequest("type 参数不能为空");
    var typeValues = filterDict["type"].Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);


    var materials = _context.Materials
      .Where(m => typeValues.Contains(m.Type))
      .Select(m => new MaterialDto
      {
        Id = m.Id,
        ProductId = m.ProductId,
        Name = m.Name,
        Type = m.Type,
        Unit = m.Unit
      })
      .ToList();

    if (typeValues.Contains("FinishedGood"))
    {
      var finishedGoodsWithBOM = _context.BOMs
        .Select(b => b.ProductId)
        .Distinct()
        .ToList();
      materials = materials.Where(m => !finishedGoodsWithBOM.Contains(m.ProductId)).ToList();
    }
    // 应用分页
    if (rangeArray == null || rangeArray.Length < 2)
      return BadRequest("range 参数无效");

    int start = rangeArray[0];
    int end = rangeArray[1];
    int limit = end - start + 1;

    // 3. 返回数据并带 Content-Range
    Response.Headers.Append("Content-Range", $"materials {(1 - 1) * 10000}-{(1 - 1) * 10000 + materials.Count - 1}/{materials.Count}");

    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(materials);
  }

  [Authorize]
  [HttpGet("{id}")]
  public async Task<IActionResult> Get(int id)
  {
    var bom = await _context.BOMs
       .Include(b => b.Items!)
       .FirstOrDefaultAsync(b => b.Id == id);

    if (bom == null) return NotFound();

    var product = await _context.Materials
        .FirstOrDefaultAsync(m => m.ProductId == bom.ProductId);

    var items = new List<BOMItemDto>();
    var packagingItems = new List<BOMItemDto>();

    foreach (var item in bom.Items!)
    {
      var material = await _context.Materials
          .FirstOrDefaultAsync(m => m.ProductId == item.ProductId);

      var dto = new BOMItemDto
      {
        Id = item.Id,
        BOMId = item.BOMId,
        ProductId = item.ProductId,
        Quantity = item.Quantity ?? 0,
        Unit = material?.Unit ?? string.Empty,
        Proportion = item.Proportion ?? 0,
        Material = material == null ? null : new MaterialDto
        {
          Id = material.Id,
          ProductId = material.ProductId,
          Name = material.Name,
          Type = material.Type,
          Unit = material.Unit
        }
      };

      if (material != null && material.Type == "RawMaterial")
        items.Add(dto);
      else if (material != null && material.Type == "PackagingMaterial")
        packagingItems.Add(dto);
    }

    var bomDto = new BOMDto
    {
      Id = bom.Id,
      ProductId = bom.ProductId,
      Version = bom.Version,
      BlendSize = bom.BlendSize,
      LossRate = bom.LossRate,
      CreatedAt = bom.CreatedAt,
      Product = product == null ? null : new MaterialDto
      {
        Id = product.Id,
        ProductId = product.ProductId,
        Name = product.Name,
        Type = product.Type,
        Unit = product.Unit
      },
      Items = items,
      PackagingItems = packagingItems // 你需要在 BOMDto 中添加这个属性
    };

    return Ok(bomDto);
  }

  [Authorize]
  [HttpPost]
  public async Task<IActionResult> Create(BOM bom)
  {
    var items = bom.Items?.ToList(); // 先保存 Items
    bom.Items = null; // 防止 EF 自动插入 Items
                      // items 为空直接返回错误
    if (items == null || !items.Any())
    {
      return BadRequest("BOM 的物料项不能为空。");
    }


    foreach (var item in items)
    {
      var materialExists = await _context.Materials.AnyAsync(m => m.ProductId == item.ProductId);
      if (!materialExists)
      {
        return BadRequest($"物料编号 {item.ProductId} 不存在，无法保存 BOM。");
      }
    }


    // 检查 BOM 的 Product 类型
    var product = await _context.Materials.FirstOrDefaultAsync(m => m.ProductId == bom.ProductId);
    if (product == null)
    {
      return BadRequest($"产品编号 {bom.ProductId} 不存在，无法保存 BOM。");
    }

    // 检查 items 中 type 为 RawMaterial 的 proportion 总和
    // 验证 quantity 总和是否为 blendSize

    var rawMaterialQuantitySum = items
        .Where(i =>
        {
          var material = _context.Materials.FirstOrDefault(m => m.ProductId == i.ProductId);
          return material != null && material.Type == "RawMaterial";
        })
        .Sum(i => i.Quantity ?? 0);

    if (rawMaterialQuantitySum > 0 && Math.Round(rawMaterialQuantitySum, 2) != bom.BlendSize)
    {
      return BadRequest($"所有原材料项的数量总和必须等于配料总量 {bom.BlendSize}，当前总和为 {rawMaterialQuantitySum}。");
    }

    bom.CreatedAt = DateTime.UtcNow;
    _context.BOMs.Add(bom);
    await _context.SaveChangesAsync(); // 保存后才能获取 bom.Id

    if (items != null && items.Any())
    {
      foreach (var item in items)
      {
        item.Id = 0; // 让数据库自增主键
        item.BOMId = bom.Id; // 外键关联
        item.Material = null; // 断开导航属性，避免 EF 跟踪异常
        _context.BOMItems.Add(item);
      }
      await _context.SaveChangesAsync();
    }

    return CreatedAtAction(nameof(Get), new { id = bom.Id }, bom);
  }

  [Authorize]
  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, BOM updatedBom)
  {
    var existing = await _context.BOMs
        .Include(b => b.Items)
        .FirstOrDefaultAsync(b => b.Id == id);
    if (existing == null) return NotFound();

    existing.Version = updatedBom.Version;
    existing.ProductId = updatedBom.ProductId;
    existing.BlendSize = updatedBom.BlendSize;
    existing.LossRate = updatedBom.LossRate;

    // 验证 quantity 总和是否为 blendSize
    if (updatedBom.Items != null)
    {
      var rawMaterialQuantitySum = updatedBom.Items
          .Where(i =>
          {
            var material = _context.Materials.FirstOrDefault(m => m.ProductId == i.ProductId);
            return material != null && material.Type == "RawMaterial";
          })
          .Sum(i => i.Quantity ?? 0);

      if (rawMaterialQuantitySum > 0 && Math.Round(rawMaterialQuantitySum, 2) != existing.BlendSize)
      {
        return BadRequest($"所有原材料项的数量总和必须等于配料总量 {existing.BlendSize}，当前总和为 {rawMaterialQuantitySum}。");
      }

    }

    // 清空旧的项，重新添加
    _context.BOMItems.RemoveRange(existing.Items!);

    if (updatedBom.Items != null)
    {
      foreach (var item in updatedBom.Items)
      {
        item.Id = 0; // 让数据库自增主键
        item.BOMId = existing.Id; // 关键：设置 BOMId
        item.Material = null; // 断开导航属性，避免 EF 跟踪异常

        _context.BOMItems.Add(item);
        Console.WriteLine($"Add BOMItem: ProductId={item.ProductId}, BOMId={item.BOMId}, Quantity={item.Quantity}");
      }
    }

    try
    {
      await _context.SaveChangesAsync();
    }
    catch (Exception ex)
    {
      Console.WriteLine("保存 BOMItem 失败：" + ex.Message);
      throw;
    }

    Response.Headers.Append("Cache-Control", "no-store, no-cache, must-revalidate");
    Response.Headers.Append("Pragma", "no-cache");
    Response.Headers.Append("Expires", "0");
    return Ok(existing);
  }

  [Authorize]
  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(int id)
  {
    var bom = await _context.BOMs
        .Include(b => b.Items)
        .FirstOrDefaultAsync(b => b.Id == id);
    if (bom == null) return NotFound();

    _context.BOMItems.RemoveRange(bom.Items!);
    _context.BOMs.Remove(bom);
    await _context.SaveChangesAsync();
    return NoContent();
  }

  [Authorize]
  // 根据 BOM 和生产数量，生成用料清单
  [HttpPost("{id}/calculate")]
  public async Task<IActionResult> CalculateRequiredMaterials(int id, [FromQuery] int quantity)
  {
    var bom = await _context.BOMs
        .Include(b => b.Items!)
        .FirstOrDefaultAsync(b => b.Id == id);
    if (bom == null) return NotFound();

    var result = bom.Items!.Select(i => new
    {
      ProductId = i.ProductId,

      RequiredQty = i.Quantity * quantity
    });

    return Ok(result);
  }

  [HttpOptions]
  public IActionResult Options()
  {
    Response.Headers.Append("Access-Control-Allow-Origin", "*");
    Response.Headers.Append("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, OPTIONS");
    Response.Headers.Append("Access-Control-Allow-Headers", "Content-Type, Authorization");
    return Ok();
  }

  [Authorize]
  [HttpPost("import")]
  public async Task<IActionResult> ImportBom(IFormFile file)
  {
    if (file == null || file.Length == 0)
      return BadRequest("No file uploaded");

    var (successCount, errorBoms) = await _bomService.ImportAsync(file.OpenReadStream(), "template2");
    return Ok(new { BOMCount = successCount, ErrorBOMs = errorBoms });

  }

  [Authorize]
  [HttpGet("{id}/items")]
  public async Task<IActionResult> GetBOMItems(int id)
  {
    var bom = await _context.BOMs
        .Include(b => b.Items!)
        .FirstOrDefaultAsync(b => b.Id == id);

    if (bom == null) return NotFound();

    var items = bom.Items!.Select(item =>
    {
      var material = _context.Materials.FirstOrDefault(m => m.ProductId == item.ProductId);
      return new BOMItemDto
      {
        Id = item.Id,
        BOMId = item.BOMId,
        ProductId = item.ProductId,
        Quantity = item.Quantity ?? 0,
        Proportion = Math.Round(item.Proportion ?? 0, 8),
        Material = material == null ? null : new MaterialDto
        {
          Id = material.Id,
          ProductId = material.ProductId,
          Name = material.Name,
          Type = material.Type,
          Unit = material.Unit
        }
      };
    }).ToList();

    return Ok(items);
  }

  [Authorize]
  [HttpPost("listByOrders")]
  public async Task<IActionResult> ListByOrders([FromBody] CalculateMaterialsRequest request)
  {
    if (request == null || request.OrderIds == null || !request.OrderIds.Any())
    {
      return BadRequest("订单 ID 不能为空");
    }

    // 获取订单信息
    var orders = await _context.SimpleSalesOrders
        .Where(o => request.OrderIds.Contains(o.Id))
        .Select(o => o.ProductId)
        .Distinct()
        .ToListAsync();

    if (!orders.Any())
    {
      return NotFound("未找到相关订单的产品");
    }

    // 获取 BOM 信息，并在 GroupBy 之前加载 Items
    var boms = await _context.BOMs
        .Include(b => b.Items) // 在 GroupBy 之前加载 Items
        .Where(b => orders.Contains(b.ProductId))
        .ToListAsync();

    // 在内存中分组并取最新版本
    var distinctBoms = boms
        .GroupBy(b => b.ProductId)
        .Select(g => g.OrderByDescending(b => b.Version).First())
        .ToList();

    if (!distinctBoms.Any())
    {
      return NotFound("未找到相关产品的 BOM");
    }

    // 获取所有相关的 Product 信息
    var productIds = distinctBoms.Select(b => b.ProductId)
        .Union(distinctBoms.SelectMany(b => b.Items.Select(i => i.ProductId)))
        .Distinct()
        .ToList();

    var materials = await _context.Materials
        .Where(m => productIds.Contains(m.ProductId))
        .ToDictionaryAsync(m => m.ProductId, m => new { m.Name, m.Type, m.Unit });

    // 返回结果
    var result = distinctBoms.Select(b => new
    {
      b.Id,
      b.ProductId,
      ProductName = materials.TryGetValue(b.ProductId, out var bomMaterial) ? bomMaterial.Name : "未知产品",
      b.Version,
      b.BlendSize,
      b.LossRate,
      b.CreatedAt,
      Items = b.Items.Select(item => new
      {
        item.Id,
        item.BOMId,
        item.ProductId,
        ProductName = materials.TryGetValue(item.ProductId, out var itemMaterial) ? itemMaterial.Name : "未知物料",
        Type = materials.TryGetValue(item.ProductId, out var itemMaterialType) ? itemMaterialType.Type : "未知类型",
        item.Quantity,
        item.Proportion,
        Unit = materials.TryGetValue(item.ProductId, out var itemMaterialUnit) ? itemMaterialUnit.Unit : "未知单位",
      })
    }).OrderBy(r => r.ProductId).ToList();

    return Ok(result);
  }

  [Authorize]
  [HttpPost("batchDelete")]
  public async Task<IActionResult> BatchDelete([FromBody] List<int> ids)
  {
    if (ids == null || !ids.Any())
    {
      return BadRequest("未提供任何要删除的BOM ID。");
    }

    // 查询所有匹配的订单
    var bOMs = await _context.BOMs
        .Where(s => ids.Contains(s.Id))
        .ToListAsync();

    if (!bOMs.Any())
    {
      return NotFound("未找到任何匹配的Bom。");
    }

    _context.BOMs.RemoveRange(bOMs);

    try
    {
      await _context.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
      // 外键约束导致删除失败
      return Conflict(new { message = "部分bom已被其他数据引用，无法删除。" });
    }

    return NoContent();
  }

  [Authorize]
  [HttpGet("sap")]
  public async Task<IActionResult> SyncBomFromSap([FromServices] BomSyncHostedService hostedService)
  {
    await hostedService.TriggerRunAsync();
    return Ok(new { message = "Bom sync task triggered successfully." });

  }

  [Authorize]
  [HttpPost("calculate-materials")]
  public async Task<IActionResult> CalculateMaterials([FromBody] CalculateMaterialsRequestBody request)
  {
    if (request == null || request.products == null || !request.products.Any())
      return BadRequest("products 参数不能为空");

    // 收集需要查询的成品 productId
    var productIds = request.products
      .Select(p => p.productId?.ToString() ?? string.Empty)
      .Where(s => !string.IsNullOrWhiteSpace(s))
      .Distinct()
      .ToList();

    if (!productIds.Any())
      return BadRequest("无效的 products 列表");

    // 载入相关 BOM（包含 Items），并在内存中取每个成品的最新版本
    var boms = await _context.BOMs
      .Include(b => b.Items)
      .Where(b => productIds.Contains(b.ProductId))
      .ToListAsync();

    // 载入成品的 material 信息（用来支持按 proportion 计算）
    var productMaterials = await _context.Materials
      .Where(m => productIds.Contains(m.ProductId))
      .ToDictionaryAsync(m => m.ProductId, m => m);

    // 逐个产品累加物料需求
    var totals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
    var filterMaterials = request.materials?.Select(m => m.ToString()).Where(s => !string.IsNullOrWhiteSpace(s)).ToHashSet(StringComparer.OrdinalIgnoreCase);


    var blendsRequired = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    int blendAdjust = 1; // 如需调整，可从 request 扩展参数传入
    int lossRate = 2;   // 如需调整，可从 request 扩展参数传入
    foreach (var p in request.products)
    {
      var pid = p.productId?.ToString();
      if (string.IsNullOrWhiteSpace(pid)) continue;

      // 假设每个成品只有一个 BOM，直接取第一个匹配的
      var bom = boms.FirstOrDefault(b => b.ProductId == pid);
      if (bom == null) continue;

      // productSize：优先取 product.Size，若无则默认为 1
      decimal productSize = 1m;
      if (productMaterials.TryGetValue(pid, out var prodMat) && prodMat.Size.HasValue && prodMat.Size.Value > 0m)
        productSize = prodMat.Size.Value;

      // order.Quantity 在此场景用 p.cans 表示要生产的罐数
      decimal orderQuantity = p.cans;

      int blendCount;
      if (bom.BlendSize > 0m)
      {
        blendCount = (int)(Math.Ceiling(orderQuantity * (productSize / bom.BlendSize)) + blendAdjust);
      }
      else
      {
        // 如果 bom.BlendSize 无效，退回到按总配料量向上取整
        blendCount = (int)(Math.Ceiling(orderQuantity * productSize) + blendAdjust);
      }

      if (blendCount < 0) blendCount = 0;

      if (blendsRequired.ContainsKey(pid))
        blendsRequired[pid] += blendCount;
      else
        blendsRequired[pid] = blendCount;
    }

    // 计算各物料总需求
    // 根据每个产品的 blend 数量，计算物料总需求
    foreach (var kv in blendsRequired)
    {
      var pid = kv.Key;
      var blendCount = kv.Value;

      // 找到对应的 BOM（假设只有一个）
      var bom = boms.FirstOrDefault(b => b.ProductId == pid);
      if (bom == null || bom.Items == null) continue;

      foreach (var item in bom.Items)
      {
        var matPid = item.ProductId;
        // 过滤指定 materials（如果有）
        if (filterMaterials != null && filterMaterials.Any() && !filterMaterials.Contains(matPid))
          continue;

        // 计算每个标准 blend 所需该物料的量（优先使用 Quantity，否则用 Proportion 计算）
        decimal qtyPerStandardBlend = 0m;
        if (item.Quantity.HasValue && item.Quantity.Value > 0m)
        {
          qtyPerStandardBlend = Math.Round((decimal)(item.Quantity * (1 + (lossRate / 100m))), 2);
        }

        else
        {
          // 无法计算该物料的单个 blend 用量，跳过
          continue;
        }

        // 根据该产品需要的 blendCount 计算最终需求量
        var required = qtyPerStandardBlend * blendCount;
        if (required == 0m) continue;

        if (totals.ContainsKey(matPid)) totals[matPid] += required;
        else totals[matPid] = required;
      }
    }

    return Ok(new { totals });
  }



}

public class CalculateMaterialsProduct
{
  public string? productId { get; set; }
  public decimal cans { get; set; }
}

public class CalculateMaterialsRequestBody
{
  public List<CalculateMaterialsProduct>? products { get; set; }
  public List<string>? materials { get; set; } // 可选：只返回这些物料
}
