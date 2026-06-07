using Microsoft.EntityFrameworkCore;
using SAPManagementApi.Dtos;
using SAPClient.Client;
public class MaterialSyncService
{
  private readonly AppDbContext _context;

  public MaterialSyncService(AppDbContext context)
  {
    _context = context;
  }

  public async Task SyncMaterialsAsync()
  {
    MaterialClientHelper clientHelper = new MaterialClientHelper();
    var materials = await clientHelper.GetMaterialAsync(); // 返回的是一个材料列表

    if (materials == null || !materials.Any())
      return;

    foreach (var material in materials)
    {
      // 检查数据库中是否已存在相同的材料
      var existingMaterial = await _context.Materials
          .FirstOrDefaultAsync(m => m.ProductId == material.ProductId);

      var Type = "";
      var Unit = "KGM";
      if (material.Type == "RAW_MATERIAL")
      {
        Type = "RawMaterial";
        Unit = "KGM";
      }

      else if (material.Type == "PACKAGING")
      {
        Type = "PackagingMaterial";
        Unit = "EA";
      }

      else if (material.Type == "FINISHED")
        Type = "FinishedGood";
      else continue; // 如果类型不匹配，跳过该材料

      //计算一罐奶粉的size
      decimal CanSize = 0;
      if (Type == "FinishedGood")
      {
        // 查找 UnitConversion 表，找到与当前库存单位相关的转换记录
        var unitConversion = material.UnitConversions;
        if (unitConversion != null && unitConversion.Count > 0)
        {
          var canConversion = unitConversion.FirstOrDefault(uc =>
           (uc.CorrespondingUnitCode == "XCX" && uc.UnitCode == "KGM") || uc.CorrespondingUnitCode == "KGM" && uc.UnitCode == "XCX");
          if (canConversion != null)
          {
            if (canConversion.CorrespondingUnitCode == "XCX" && canConversion.UnitCode == "KGM")
              CanSize = canConversion.UnitValue;
            else
              CanSize = canConversion.CorrespondingUnitValue;
          }
          else
          {
            Console.WriteLine($"No CAN unit conversion found for MaterialUUID {material.UUID} with Unit {material.Unit}. Using default size 0.");
          }
        }
        else
        {
          Console.WriteLine($"No unit conversions found for MaterialUUID {material.UUID}. Using default size 0.");
        }

      }







      if (string.IsNullOrEmpty(material.Unit))
        continue; // 如果基本单位为空，跳过该材料

      if (existingMaterial == null)
      {
        // 如果不存在，则添加到数据库
        var newMaterial = new Material
        {
          ProductId = material.ProductId,
          Name = material.Name,
          Description = material.Description,
          Type = Type,
          Unit = Unit,
          Size = CanSize,
          UUID = material.UUID,
        };
        await _context.Materials.AddAsync(newMaterial);

        // 保存 MaterialUnitConversion 数据
        if (material.UnitConversions != null && material.UnitConversions.Any())
        {
          foreach (var conversion in material.UnitConversions)
          {
            var newConversion = new MaterialUnitConversion
            {
              ProductId = material.ProductId,
              UnitValue = conversion.UnitValue,
              UnitCode = conversion.UnitCode,
              CorrespondingUnitValue = conversion.CorrespondingUnitValue,
              CorrespondingUnitCode = conversion.CorrespondingUnitCode
            };
            await _context.MaterialUnitConversions.AddAsync(newConversion);
          }
        }
      }
      else
      {
        // 如果已存在，更新数据
        existingMaterial.Name = material.Name;
        existingMaterial.Description = material.Description;
        existingMaterial.Type = Type;
        existingMaterial.Unit = Unit;
        existingMaterial.Size = CanSize;
        existingMaterial.UUID = material.UUID;

        // 删除现有的 MaterialUnitConversion 数据
        var existingConversions = _context.MaterialUnitConversions
            .Where(c => c.ProductId == material.ProductId);
        _context.MaterialUnitConversions.RemoveRange(existingConversions);

        // 添加新的 MaterialUnitConversion 数据
        if (material.UnitConversions != null && material.UnitConversions.Any())
        {
          foreach (var conversion in material.UnitConversions)
          {
            var newConversion = new MaterialUnitConversion
            {
              ProductId = material.ProductId,
              UnitValue = conversion.UnitValue,
              UnitCode = conversion.UnitCode,
              CorrespondingUnitValue = conversion.CorrespondingUnitValue,
              CorrespondingUnitCode = conversion.CorrespondingUnitCode
            };
            await _context.MaterialUnitConversions.AddAsync(newConversion);
          }
        }
      }
    }

    // 保存更改到数据库
    await _context.SaveChangesAsync();
  }
}