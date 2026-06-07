using Microsoft.EntityFrameworkCore;
using SAPManagementApi.Dtos;
using SAPClient.Client;
public class BomSyncService
{
  private readonly AppDbContext _context;

  public BomSyncService(AppDbContext context)
  {
    _context = context;
  }

  public async Task SyncBomAsync()
  {
    BOMClientHelper clientHelper = new BOMClientHelper();
    var bomApiDtos = await clientHelper.GetBOMAsync(); // 返回的是一个材料列表

    if (bomApiDtos == null || !bomApiDtos.Any())
    {
      Console.WriteLine("No BOM data retrieved from SAP.");
      return;
    }

    // 创建一个 ProductId 和 Type 的字典
    var productTypeDictionary = await _context.Materials
        .ToDictionaryAsync(m => m.ProductId, m => m.Type);

    foreach (var bom in bomApiDtos)
    {
      // 检查数据库中是否已存在相同的bom
      var existingBom = await _context.BOMs
          .FirstOrDefaultAsync(b => b.ProductId == bom.ProductId);
      var blendSize = bom.BlendSize; // 如果 SAP 返回的 BlendSize 为 null，则默认设置为 1

      if (existingBom == null)
      {
        // 判断 item 的 quantity 总和是否等于 blendSize，并且只计算 RawMaterial 类型的 Items
        var totalQuantity = bom.Items
            .Where(i => productTypeDictionary.ContainsKey(i.ProductId) && productTypeDictionary[i.ProductId] == "RawMaterial")
            .Sum(i => i.Quantity);

        // 四舍五入为整数后进行比较
        if (Math.Round(totalQuantity) != Math.Round(blendSize))
        {
          Console.WriteLine($"BOM for ProductId {bom.ProductId} has inconsistent BlendSize and total RawMaterial item quantity. Skipping.");
          continue;
        }

        //如果items为空，就跳过
        if (bom.Items == null || !bom.Items.Any())
        {
          Console.WriteLine($"BOM for ProductId {bom.ProductId} has no items. Skipping.");
          continue;
        }
        //检查bom的productId是否是finishedgood类型
        var existingProduct = await _context.Materials.FirstOrDefaultAsync(m => m.ProductId == bom.ProductId);
        if (existingProduct == null || existingProduct.Type != "FinishedGood")
        {
          Console.WriteLine($"Product with ProductId {bom.ProductId} is not a FinishedGood. Skipping BOM.");
          continue; // 跳过这个 bom，不进行同步
        }
        // 也检查bom的productId在material表中是否存在
        var product = await _context.Materials.FirstOrDefaultAsync(m => m.ProductId == bom.ProductId);
        if (product == null)
        {
          Console.WriteLine($"Product with ProductId {bom.ProductId} does not exist. Skipping BOM.");
          continue;
        }
        //检查所有的item对应的productId是不是存在，如果不存在，就跳过这个bom
        bool allItemsExist = true;
        foreach (var item in bom.Items)
        {
          var material = await _context.Materials.FirstOrDefaultAsync(m => m.ProductId == item.ProductId);
          if (material == null)
          {
            allItemsExist = false;
            Console.WriteLine($"Material with ProductId {item.ProductId} does not exist. Skipping BOM for ProductId {bom.ProductId}.");
            break;
          }
        }
        if (!allItemsExist)
        {
          Console.WriteLine($"Skipping BOM for ProductId {bom.ProductId} due to missing materials.");
          continue;
        }
        var newBom = new BOM
        {
          ProductId = bom.ProductId,

          BlendSize = blendSize,
          CreatedAt = DateTime.UtcNow
        };
        await _context.BOMs.AddAsync(newBom);
        await _context.SaveChangesAsync();

        // 保存 bomItem 数据
        if (bom.Items != null && bom.Items.Any())
        {
          foreach (var item in bom.Items)
          {
            var newItem = new BOMItem
            {
              BOMId = newBom.Id,
              ProductId = item.ProductId,
              Quantity = item.Quantity,

            };
            await _context.BOMItems.AddAsync(newItem);
          }
        }
      }
      else
      {
        // 如果已存在，更新数据
        existingBom.BlendSize = bom.BlendSize;
        // 更新 BOMItems
        var existingItems = _context.BOMItems.Where(i => i.BOMId == existingBom.Id).ToList();
        _context.BOMItems.RemoveRange(existingItems);
        if (bom.Items != null && bom.Items.Any())
        {
          foreach (var item in bom.Items)
          {
            var newItem = new BOMItem
            {
              BOMId = existingBom.Id,
              ProductId = item.ProductId,
              Quantity = item.Quantity,
            };
            await _context.BOMItems.AddAsync(newItem);
          }
        }
      }
    }

    // 保存更改到数据库
    await _context.SaveChangesAsync();
  }
}
