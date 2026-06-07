using Microsoft.EntityFrameworkCore;
using SAPManagementApi.Dtos;
using SAPClient.Client;
public class InventorySyncService
{
  private readonly AppDbContext _context;

  public InventorySyncService(AppDbContext context)
  {
    _context = context;
  }

  public async Task SyncInventoryAsync()
  {
    InventoryClientHelper clientHelper = new InventoryClientHelper();
    var inventoryApiDtos = await clientHelper.GetInventoryAsync(); // 返回的是一个材料列表

    if (inventoryApiDtos == null || !inventoryApiDtos.Any())
    {
      Console.WriteLine("No inventory data retrieved from SAP.");
      return;
    }

    // 构造一个 Dictionary 存储 Material 的 UUID 和 ProductId 的关系
    // var materialDictionary = await _context.Materials
    //     .ToDictionaryAsync(m => m.UUID, m => new { m.ProductId, m.Unit });

        var materialDictionary = await _context.Materials
    .Where(m => m.UUID != null)
    .ToDictionaryAsync(
        m => m.UUID!,
        m => new { m.ProductId, m.Unit }
    );


    foreach (var inventory in inventoryApiDtos)
    {
      // 检查当前库存的 UUID 是否存在于字典中
      if (!materialDictionary.TryGetValue(inventory.MaterialUUID, out var materialInfo))
      {
        Console.WriteLine($"Material with UUID {inventory.MaterialUUID} not found in the database. Skipping inventory record.");
        continue;
      }

      var productId = materialInfo.ProductId;
      if (productId == "101610") //跳过这个物料
      {
        Console.WriteLine($"Material with UUID {inventory.MaterialUUID} has ProductId 100181, skipping as per requirement.");
      }

      var materialUnit = materialInfo.Unit;

      // 查找 UnitConversion 表，找到与当前库存单位相关的转换记录
      //   var unitConversion = await _context.MaterialUnitConversions
      //  .FirstOrDefaultAsync(uc =>
      //      uc.ProductId == productId && // 添加 ProductId 作为查询条件
      //      ((uc.UnitCode == inventory.UnitCode && uc.CorrespondingUnitCode == materialUnit) ||
      //       (uc.CorrespondingUnitCode == inventory.UnitCode && uc.UnitCode == materialUnit)));
      //   decimal convertedQuantity = inventory.Quantity;

      //   if (unitConversion != null && inventory.UnitCode != materialUnit)
      //   {
      //     // 根据转换方向进行数量转换
      //     if (unitConversion.UnitCode == inventory.UnitCode && unitConversion.CorrespondingUnitCode == materialUnit)
      //     {
      //       convertedQuantity = inventory.Quantity * (unitConversion.CorrespondingUnitValue / unitConversion.UnitValue);
      //     }
      //     else if (unitConversion.CorrespondingUnitCode == inventory.UnitCode && unitConversion.UnitCode == materialUnit)
      //     {
      //       convertedQuantity = inventory.Quantity * (unitConversion.UnitValue / unitConversion.CorrespondingUnitValue);
      //     }
      //   }
      //   else
      //   {
      //     Console.WriteLine($"No unit conversion found for MaterialUUID {inventory.MaterialUUID} with Unit {inventory.UnitCode}. Using original quantity.");

      //   }

      // 静态调用转换服务
      decimal convertedQuantity = await QuantityConverterService.ConvertQuantityAsync(
        _context,
        int.Parse(productId), // 确保 productId 是 int 类型
        inventory.UnitCode,
        materialUnit,
        inventory.Quantity
      );


      // 检查数据库中是否已存在相同的库存记录
      var existingStock = await _context.Stocks
          .FirstOrDefaultAsync(s => s.ProductId == productId);

      convertedQuantity = Math.Round(convertedQuantity, 2); // 保留两位小数
      if (existingStock == null)
      {
        // 如果不存在，则添加到数据库
        var newStock = new Stock
        {
          ProductId = productId,
          Quantity = convertedQuantity,
        };
        await _context.Stocks.AddAsync(newStock);
      }
      else
      {
        // 如果已存在，更新库存数据
        existingStock.Quantity = convertedQuantity;
      }
    }

    // 保存更改到数据库
    await _context.SaveChangesAsync();
    Console.WriteLine("Inventory data synced successfully.");
  }
}
