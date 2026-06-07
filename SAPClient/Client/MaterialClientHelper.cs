using System.Net.Http;
using System.Threading.Tasks;
using SAPService; // Add this if QueryMaterialInClient is defined in SAPService namespace
using SAPManagementApi.Dtos;
namespace SAPClient.Client
{
  public class MaterialClientHelper
  {

    public async Task<List<MaterialApiDto>> GetMaterialAsync()
    {
      var materialClient = SapClientFactory.CreateMaterialClient(SapConfig.MaterialServiceUrl);
      try
      {
        var materials = await GetAllMaterialsAsync(materialClient);

        // 排序并输出汇总结果（按 ID）
        var sorted = materials
          .OrderBy(m => m.ProductId, StringComparer.OrdinalIgnoreCase)
          .ToList();

        Console.WriteLine($"汇总完成，共 {sorted.Count} 条，按 ID 排序：");
        // foreach (var m in sorted)
        // {
        //   Console.WriteLine($"物料productID: {m.ProductId} | 名称: {m.Name} | 类型: {m.Type} | 基本单位: {m.Unit}" +
        //     $" | 描述: {m.Description}" +
        //     $" | UUID: {m.UUID}" +
        //     (m.UnitConversions != null && m.UnitConversions.Count > 0 ?
        //       " | 单位换算: " + string.Join(", ", m.UnitConversions.Select(uc => $"{uc.UnitValue} {uc.UnitCode} = {uc.CorrespondingUnitValue} {uc.CorrespondingUnitCode}"))
        //       : ""
        //     ));
        // }

        Console.WriteLine("所有物料数据已获取完成。");
        return sorted;
      }
      catch (Exception ex)
      {
        Console.WriteLine("调用失败：" + ex.Message);
        return new List<MaterialApiDto>();
      }
    }


    private static async Task<List<MaterialApiDto>> GetAllMaterialsAsync(QueryMaterialInClient client)
    {
      // 请求对象 —— 不加筛选条件，直接取前 300 条
      int pageSize = 300; // 每次调用获取的最大数量
                          // ObjectID lastReturnedObjectID = null; // 用于分页的最后返回对象 ID
      bool hasMoreData = true;
      var materials = new List<MaterialApiDto>();
      SAPService.ObjectID lastReturnedObjectID = null;
      await client.OpenAsync();
      while (hasMoreData)
      {
        var request = new MaterialByElementsQueryMessage_sync
        {
          ProcessingConditions = new SAPService.QueryProcessingConditions
          {
            QueryHitsMaximumNumberValue = pageSize,
            QueryHitsMaximumNumberValueSpecified = true,
            LastReturnedObjectID = lastReturnedObjectID
          }
        };

        var response = await client.FindByElementsAsync(request);

        if (response?.MaterialByElementsResponse_sync?.Material != null &&
            response.MaterialByElementsResponse_sync.Material.Length > 0)
        {
          foreach (var material in response.MaterialByElementsResponse_sync.Material)
          {
            var productId = material.InternalID?.Value ?? "N/A";
            if (productId == "101250")
            {
              Console.WriteLine("Debug");
            }
            var name = material.Description?[0]?.Description.Value ?? "N/A";

            var type = material.ProductCategoryID ?? "N/A";
            // var baseUom = material.BaseMeasureUnitCode;
            var unit = material.PlanningMeasureUnitCode;
            var description = material.Description?[0]?.Description.Value ?? "N/A";
            var materialUUID = material.UUID != null ? material.UUID.Value : "N/A";
            var unitConversions = new List<UnitConversionDto>();
            if (material.QuantityConversion != null)
            {
              foreach (var qc in material.QuantityConversion)
              {
                if (qc.Quantity != null && qc.CorrespondingQuantity != null)
                {
                  unitConversions.Add(new UnitConversionDto(
                    qc.Quantity.Value,
                    qc.Quantity.unitCode ?? "N/A",
                    qc.CorrespondingQuantity.Value,
                    qc.CorrespondingQuantity.unitCode ?? "N/A"
                  ));
                }
              }
            }
            materials.Add(new MaterialApiDto(productId, name, type, unit, description, materialUUID, unitConversions));
          }

          lastReturnedObjectID = response.MaterialByElementsResponse_sync.ProcessingConditions.LastReturnedObjectID;
          hasMoreData = response.MaterialByElementsResponse_sync.ProcessingConditions.MoreHitsAvailableIndicator;
        }
        else
        {
          hasMoreData = false;
        }
      }
      await client.CloseAsync();
      return materials;
    }

  }



}