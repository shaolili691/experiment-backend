public interface ICopilotService
{
    Task<string> ConvertCodeAsync(int specificationId, string prompt, string aiMode);
    Task<string> CallLMApiAsync(string model, string customPrompt, string sourceCode);
}
