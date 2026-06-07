using System.Text.Json.Serialization;

public class ConvertCodeRequest
{
    [JsonPropertyName("aiModel")]
    public string IModel { get; set; } = "";
    
    [JsonPropertyName("customPrompt")]
    public string CustomPrompt { get; set; } = "";
    
    [JsonPropertyName("sourceCode")]
    public string SourceCode { get; set; } = "";
}

public class ConvertCodeResponse
{
    public string ConvertedCode { get; set; } = "";
}

public class ConvertCodeSaveRequest
{
    public int SpecificationId { get; set; }
    public string AiMode { get; set; } = "";
    public string GherkinCode { get; set; } = "";
    public string Prompt { get; set; } = "";
    public int CodeType { get; set; } = 1; // 1 = Gherkin, 2 = Playwright
}