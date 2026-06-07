using System;
using System.ServiceModel;
using SAPService; // WSDL 命名空间
using SAPBOMService; // WSDL 命名空间
using SAPInventoryService; // WSDL 命名空间

public static class SapClientFactory
{
  private static string Username => SapConfig.Username; // Ensure SapConfig.Username is static
  private static string Password => SapConfig.Password; // Ensure SapConfig.Password is static

  private static BasicHttpBinding CreateBinding(int timeoutMinutes = 10)
  {
    return new BasicHttpBinding(BasicHttpSecurityMode.Transport)
    {
      Security = new BasicHttpSecurity
      {
        Mode = BasicHttpSecurityMode.Transport,
        Transport = new HttpTransportSecurity
        {
          ClientCredentialType = HttpClientCredentialType.Basic
        }
      },
      MaxReceivedMessageSize = 50_000_000,
      MaxBufferSize = 50_000_000,
      MaxBufferPoolSize = 50_000_000,
      ReaderQuotas = new System.Xml.XmlDictionaryReaderQuotas
      {
        MaxArrayLength = 50_000_000,
        MaxStringContentLength = 50_000_000,
        MaxBytesPerRead = 4096,
        MaxDepth = 32,
        MaxNameTableCharCount = 50_000_000
      },
      SendTimeout = TimeSpan.FromMinutes(timeoutMinutes),
      ReceiveTimeout = TimeSpan.FromMinutes(timeoutMinutes)
    };
  }

  private static void SetClientCredentials(dynamic client)
  {
    client.ClientCredentials.UserName.UserName = Username;
    client.ClientCredentials.UserName.Password = Password;

    // 测试用忽略证书
    System.Net.ServicePointManager.ServerCertificateValidationCallback +=
        (sender, cert, chain, sslPolicyErrors) => true;
  }

  public static QueryMaterialInClient CreateMaterialClient(string serviceUrl)
  {
    var binding = CreateBinding();
    var endpoint = new EndpointAddress(serviceUrl);
    var client = new QueryMaterialInClient(binding, endpoint);

    SetClientCredentials(client);

    return client;
  }

  public static QueryProductionBillofMaterialsInClient CreateBOMClient(string serviceUrl)
  {
    var binding = CreateBinding();
    var endpoint = new EndpointAddress(serviceUrl);
    var client = new QueryProductionBillofMaterialsInClient(binding, endpoint);

    SetClientCredentials(client);

    return client;
  }

  public static YAIDGEHKY_InventoryClient CreateInventoryClient(string serviceUrl)
  {
    var binding = CreateBinding();
    var endpoint = new EndpointAddress(serviceUrl);
    var client = new YAIDGEHKY_InventoryClient(binding, endpoint);

    SetClientCredentials(client);

    return client;
  }

}
