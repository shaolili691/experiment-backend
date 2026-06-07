using System.Text.Json.Serialization;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
  Draft,        // 草稿
  Confirmed,    // 已确认
  Shipped,      // 已发货
  Completed,    // 已完成
  Cancelled     // 已取消
}