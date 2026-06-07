using System.Text.Json.Serialization;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StockStatus
{
  Confirmed,    // 已确认
  Consumed,    // 已消费
  Cancelled     // 已取消
}