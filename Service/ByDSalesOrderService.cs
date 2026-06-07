using System.Net.Http.Headers;
using System.Text.Json;

public class ByDSalesOrderService
{
  private readonly HttpClient _httpClient;

  public ByDSalesOrderService(string tenantUrl, string username, string password)
  {
    _httpClient = new HttpClient();
    _httpClient.BaseAddress = new Uri(tenantUrl);

    // Basic Auth
    var byteArray = System.Text.Encoding.ASCII.GetBytes($"{username}:{password}");
    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

    _httpClient.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));
  }

  public async Task<SalesOrderDto[]> GetSalesOrdersAsync()
  {
    var response = await _httpClient.GetAsync("SalesOrderCollection?$top=100"); // 取前100条
    response.EnsureSuccessStatusCode();

    var json = await response.Content.ReadAsStringAsync();
    var document = JsonDocument.Parse(json);

    // ByD OData 返回结果通常是 {"d":{"results":[...]}}
    var results = document.RootElement.GetProperty("d").GetProperty("results");
    return JsonSerializer.Deserialize<SalesOrderDto[]>(results.GetRawText()) ?? Array.Empty<SalesOrderDto>();
  }
}