using System.Net.Http;
using System.Threading.Tasks;
using SAPManagementApi.Dtos;
using SAPInventoryService; // Add this if YAIDGEHKY_InventoryClient is defined in SAPInventoryService namespace 

namespace SAPClient.Client
{
  public class InventoryClientHelper
  {
    public async Task<List<InventoryApiDto>> GetInventoryAsync()
    {
      var inventoryClient = SapClientFactory.CreateInventoryClient(SapConfig.InventoryServiceUrl);
      try
      {
        var inventorys = await GetAllInventorysAsync(inventoryClient);

        Console.WriteLine($"inventory 共 {inventorys.Count} 条，按 ID 排序：");

        Console.WriteLine("所有inventory数据已获取完成。");
        return inventorys;
      }
      catch (Exception ex)
      {
        Console.WriteLine("调用失败：" + ex.Message);
        return new List<InventoryApiDto>();
      }
    }

    private static async Task<List<InventoryApiDto>> GetAllInventorysAsync(SAPInventoryService.YAIDGEHKY_InventoryClient client)
    {
      List<InventoryApiDto> allStocks = new List<InventoryApiDto>();

      try
      {
        await client.OpenAsync();

        var requestMsg = new SAPInventoryService.InventoryInvetoryItemOverViewQueryAggregationOverviewSimpleByRequestMessage_sync
        {
          InventoryAggregationOverviewSimpleSelectionBy = new SAPInventoryService.InventoryAggregationOverviewSimpleByRequest
          {
            // 按 ProductID 精确匹配 100180
            SelectionByMainInventorySeparatingValuesMaterialKeyProductID = null,
            // =
            //  new[]
            //     {
            //                           new InventoryAggregationOverviewSimpleByRequestSelectionByMainInventorySeparatingValuesMaterialKeyProductID
            //                           {
            //                               InclusionExclusionCode = "I",
            //                               IntervalBoundaryTypeCode = "1",
            //                               LowerBoundaryProductID = new SAPInventoryService.ProductID { Value = "100180" },

            //                           }
            //               },

            SelectionByMainInventorySeparatingValuesInventoryRestrictedUseIndicator = new[]
                          {
                                    new InventoryAggregationOverviewSimpleByRequestSelectionByMainInventorySeparatingValuesInventoryRestrictedUseIndicator
                                    {
                                        InclusionExclusionCode = "I",
                                        IntervalBoundaryTypeCode = "1",
                                        LowerBoundaryInventoryRestrictedUseIndicator = false,//不设置值代表不考虑这个值,为true代表勾选，为false代表不勾选
                                        LowerBoundaryInventoryRestrictedUseIndicatorSpecified = true
                                    }
                                }

          },


          ProcessingConditions = new SAPInventoryService.QueryProcessingConditions
          {
            QueryHitsUnlimitedIndicator = true
          }
        };

        var response = await client.OverViewQueryAsync(requestMsg);
        var confirmation = response?.InventoryInvetoryItemOverViewQueryAggregationOverviewSimpleByConfirmation_sync;
        var overviews = confirmation?.InventoryAggregationOverview ?? Array.Empty<InventoryInvetoryItemOverViewQueryAggregationOverviewSimpleByConfirmation>();

        if (overviews.Length == 0)
        {
          Console.WriteLine("没有查询到任何库存数据。");
          return new List<InventoryApiDto>();
        }

        // 按 materialUUID 分组并求和（不做单位转换，直接累加 Quantity 的数值部分）
        var totalsByMaterial = new Dictionary<string, (decimal Total, string? Unit)>(StringComparer.OrdinalIgnoreCase);
        // 
        foreach (var item in overviews)
        {
          var materialUUID = item?.MainInventorySeparatingValues?.MaterialUUID?.Value ?? "N/A";
          var q = item?.Quantity;
          if (q == null) continue;

          var (qtyVal, unit) = ExtractQuantityValueAndUnit(q);
          if (totalsByMaterial.TryGetValue(materialUUID, out var exist))
          {
            // 如果已有单位为空且当前有单位，则采用当前单位；否则保留已有单位
            var useUnit = string.IsNullOrWhiteSpace(exist.Unit) ? unit : exist.Unit;
            totalsByMaterial[materialUUID] = (exist.Total + qtyVal, useUnit);

          }
          else
            totalsByMaterial[materialUUID] = (qtyVal, unit);
        }

        Console.WriteLine("按 MaterialUUID 汇总库存：");
        foreach (var kv in totalsByMaterial.OrderBy(k => k.Key))
        {
          Console.WriteLine(totalsByMaterial.Count);
          Console.WriteLine($"MaterialUUID: {kv.Key} | 总数量: {kv.Value.Total} | 单位: {kv.Value.Unit ?? "N/A"}");
          InventoryApiDto stock = new InventoryApiDto(kv.Key, kv.Value.Total, kv.Value.Unit ?? "N/A");
          allStocks.Add(stock);

        }
      }
      catch (Exception ex)
      {
        Console.WriteLine("查询出错: " + ex.Message);
      }
      finally
      {
#if !NET6_0_OR_GREATER
                        await client.CloseAsync();
#else
        client.Close();
#endif
      }
      return allStocks;

    }

    // 从 Quantity-like 对象提取数值部分及单位（返回 quantity, unit）
    private static (decimal Quantity, string? Unit) ExtractQuantityValueAndUnit(object qtyObj)
    {
      if (qtyObj == null) return (0m, null);
      var t = qtyObj.GetType();

      // 常见的单位属性名：unitCode / UnitCode / unit / Unit
      var unitProp = t.GetProperty("unitCode") ?? t.GetProperty("UnitCode") ?? t.GetProperty("unit") ?? t.GetProperty("Unit");
      var unitVal = unitProp?.GetValue(qtyObj)?.ToString();

      // 常见的数值属性名：Value / value / Content
      var valProp = t.GetProperty("Value") ?? t.GetProperty("value") ?? t.GetProperty("Content");
      object v = valProp != null ? valProp.GetValue(qtyObj) : null;

      decimal qty = 0m;
      if (v == null)
      {
        if (decimal.TryParse(qtyObj.ToString(), out var parsed)) qty = parsed;
      }
      else
      {
        if (v is decimal dec) qty = dec;
        else if (v is double d) qty = (decimal)d;
        else if (v is float f) qty = (decimal)f;
        else if (v is long l) qty = l;
        else if (v is int i) qty = i;
        else if (v is string s && decimal.TryParse(s, out var p)) qty = p;
        else
        {
          try { qty = Convert.ToDecimal(v); } catch { qty = 0m; }
        }
      }

      return (qty, unitVal);
    }


  }



}