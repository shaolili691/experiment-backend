using System.Net.Http;
using System.Threading.Tasks;
using SAPService; // Add this if QueryMaterialInClient is defined in SAPService namespace
using SAPManagementApi.Dtos;
namespace SAPClient.Client
{
  public class BOMClientHelper
  {
    public async Task<List<BomApiDto>> GetBOMAsync()
    {
      var bomClient = SapClientFactory.CreateBOMClient(SapConfig.BOMServiceUrl);
      try
      {
        var boms = await GetAllBOMsAsync(bomClient);

        var sortedBoms = boms.OrderBy(b => b.ProductId, StringComparer.OrdinalIgnoreCase).ToList();
        Console.WriteLine($"BOM 共 {sortedBoms.Count} 条，按 ID 排序：");

        Console.WriteLine("所有BOM数据已获取完成。");
        return sortedBoms;
      }
      catch (Exception ex)
      {
        Console.WriteLine("调用失败：" + ex.Message);
        return new List<BomApiDto>();
      }
    }

    private static async Task<List<BomApiDto>> GetAllBOMsAsync(SAPBOMService.QueryProductionBillofMaterialsInClient client)
    {
      var pageSize = 300; // 每次调用获取的最大数量
      var list = new List<BomApiDto>();
      SAPBOMService.ObjectID lastReturnedObjectID = null;
      bool hasMoreData = true;
      var bomSelection = new SAPBOMService.ProductionBillOfMaterialSelection();

      while (hasMoreData)
      {
        var req = new SAPBOMService.ProductionBillsOfMaterialsQueryRequest

        {

          ProcessingConditions = new SAPBOMService.QueryProcessingConditions
          {
            QueryHitsMaximumNumberValue = pageSize,
            QueryHitsMaximumNumberValueSpecified = true,
            LastReturnedObjectID = lastReturnedObjectID,


          },
          ProductionBillOfMaterials = bomSelection
        };

        var resp = await client.QueryProductionBillOfMaterialByElementsAsync(req);
        var body = resp?.ProductionBillsOfMaterialsQueryResponseMessage;

        if (body?.ProductionBillOfMaterials != null && body.ProductionBillOfMaterials.Length > 0)
        {
          foreach (var bom in body.ProductionBillOfMaterials)
          {
            var productId = bom.ProductionBillOfMaterialVariant?[0].ProductID?.ProductID.Value;
            decimal blendSize = bom.ProductionBillOfMaterialVariant?[0].ProductQuantity?.Value ?? 0m;
            var bomId = bom.ProductionBillOfMaterialID?.Value ?? "N/A";
            List<BomItemsApiDto> items = new List<BomItemsApiDto>();
            if (bom.ProductionBillOfMaterialVariant != null && bom.ProductionBillOfMaterialVariant.Length > 0)
            {

              foreach (var changeState in bom.ProductionBillOfMaterialVariant[0].ProductionBillOfMaterialVariantItemChangeState ?? Array.Empty<SAPBOMService.ProductionBillOfMaterialVariantItemChangeState>())
              {
                string ecoId = changeState.EngineeringChangeOrderID?.Value ?? "N/A";
                bool deletionIndicator = changeState.DeletionIndicator;
                DateTime validFrom = changeState.EngineeringChangeOrderValidFromDate.Date;
                var itemProductId = changeState.InputProductID?.ProductID.Value ?? "N/A";
                decimal quantity = changeState.InputProductQuantity?.Value ?? 0m;
                string itemId = changeState.ItemID;
                items.Add(new BomItemsApiDto(itemId, deletionIndicator, ecoId, validFrom, itemProductId, quantity));

              }
            }
            // filter out deleted items and only include active items
            var selectedItems = FilterAndSelectActiveBomItems(items);
            var mergedItems = MergeBomItemsByProductId(selectedItems);

            list.Add(new BomApiDto(bomId, productId, blendSize, mergedItems));
          }

          lastReturnedObjectID = body.ProcessingConditions?.LastReturnedObjectID;
          hasMoreData = body.ProcessingConditions?.MoreHitsAvailableIndicator ?? false;
        }
        else
        {
          hasMoreData = false;
        }
      }
      //if the productId is same, filter the item last one
      // 按 ProductId 分组，每组按 BomId 降序，取每组的第一个（保证相同 ProductId 只保留一条，优先 BomId 更大的）
      var distinctByProduct = list
       .GroupBy(b => (b.ProductId ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase)
       .Select(g => g.OrderByDescending(b => b.BomId).First())
       .ToList();
      return distinctByProduct;

    }

    // 按 ItemId 分组，每组按 ValidFrom 和 ECOId 降序排序，
    // 如果某组排序后的第一个元素为 DeletionIndicator==true，则丢弃整组，
    // 否则从每组取排序后的第一个元素返回集合。
    private static List<BomItemsApiDto> MergeBomItemsByProductId(IEnumerable<BomItemsApiDto> items)
    {
      if (items == null) return new List<BomItemsApiDto>();

      var merged = items
        .GroupBy(i => (i.ProductId ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase)
        .Select(g =>
        {
          // 代表项：按 ValidFrom 降序，再按 ECOId 降序，取最新的元数据
          var representative = g
            .OrderByDescending(x => x.ValidFrom)
            .ThenByDescending(x => x.ECOId ?? string.Empty)
            .First();

          var totalQty = g.Sum(x => x.Quantity);

          // 返回去重后的单条记录，ProductId 使用规范化键，Quantity 为合计
          return new BomItemsApiDto(
            ItemId: representative.ItemId,
            DeletionIndicator: false, // 已在前一步过滤，确保不是删除项
            ECOId: representative.ECOId,
            ValidFrom: representative.ValidFrom,
            ProductId: g.Key,
            Quantity: totalQty
          );
        })
        .ToList();

      return merged;
    }
    private static List<BomItemsApiDto> FilterAndSelectActiveBomItems(IEnumerable<BomItemsApiDto> items)
    {
      if (items == null) return new List<BomItemsApiDto>();
      var result = new List<BomItemsApiDto>();

      var groups = items.GroupBy(i => i.ItemId);
      foreach (var g in groups)
      {
        // 按 ValidFrom (降序) 然后按 ECOId (降序，null 使用空字符串)
        var ordered = g
          .OrderByDescending(x => x.ValidFrom)
          .ThenByDescending(x => x.ECOId ?? string.Empty)
          .ToList();

        var first = ordered.FirstOrDefault();
        if (first == null) continue;

        // 如果第一个是删除标志，则跳过（丢弃整组）
        if (first.DeletionIndicator) continue;

        // 否则保留该组的第一个
        result.Add(first);
      }

      return result;
    }


  }



}