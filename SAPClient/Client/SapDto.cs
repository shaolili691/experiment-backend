using System.Collections.Generic;

namespace SAPManagementApi.Dtos
{
  public class MaterialApiDto
  {
    public string ProductId { get; set; }
    public string Name { get; set; }
    public string Type { get; set; }
    public string Unit { get; set; }
    public string Description { get; set; }
    public string UUID { get; set; }
    public List<UnitConversionDto>? UnitConversions { get; set; }

    public MaterialApiDto(string productId, string name, string type, string unit = "N/A", string description = "N/A", string uuid = "N/A", List<UnitConversionDto>? unitConversions = null)
    {
      ProductId = productId;
      Name = name;
      Type = type;
      Unit = unit;
      Description = description;
      UUID = uuid;
      UnitConversions = unitConversions;
    }
  }

  public class UnitConversionDto
  {
    public decimal UnitValue { get; set; }
    public string UnitCode { get; set; }
    public decimal CorrespondingUnitValue { get; set; }
    public string CorrespondingUnitCode { get; set; }

    public UnitConversionDto(decimal unitValue, string unitCode, decimal correspondingUnitValue, string correspondingUnitCode)
    {
      UnitValue = unitValue;
      UnitCode = unitCode;
      CorrespondingUnitValue = correspondingUnitValue;
      CorrespondingUnitCode = correspondingUnitCode;
    }
  }

  public class BomApiDto
  {
    public string BomId { get; set; }
    public string ProductId { get; set; }
    public decimal BlendSize { get; set; }
    public List<BomItemsApiDto>? Items { get; set; }

    // 构造函数
    public BomApiDto(string bomId, string productId, decimal blendSize, List<BomItemsApiDto>? items = null)
    {
      BomId = bomId;
      ProductId = productId;
      BlendSize = blendSize;
      Items = items;

    }
  }
  public class BomItemsApiDto
  {
    public string ItemId { get; set; }
    public bool DeletionIndicator { get; set; }
    public string ECOId { get; set; }
    public DateTime ValidFrom { get; set; }
    public string ProductId { get; set; }
    public decimal Quantity { get; set; }
    // 构造函数
    public BomItemsApiDto(string ItemId, bool DeletionIndicator, string ECOId, DateTime ValidFrom, string ProductId, decimal Quantity)
    {
      this.ItemId = ItemId;
      this.DeletionIndicator = DeletionIndicator;
      this.ECOId = ECOId;
      this.ValidFrom = ValidFrom;
      this.ProductId = ProductId;
      this.Quantity = Quantity;
    }

  }

  public class InventoryApiDto
  {
    public string MaterialUUID { get; set; }
    public decimal Quantity { get; set; }
    public string UnitCode { get; set; }

    // 构造函数
    public InventoryApiDto(string materialUUID, decimal quantity, string unitCode)
    {
      MaterialUUID = materialUUID;
      Quantity = quantity;
      UnitCode = unitCode;

    }
  }


}