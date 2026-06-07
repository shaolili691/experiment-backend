using System.Runtime.InteropServices;
using System.Text;
using GitHub.Copilot.SDK;
using Microsoft.Extensions.Configuration;

public class CopilotService : ICopilotService
{
    private readonly IConfiguration _config;
    private readonly AppDbContext _context;

    public CopilotService(IConfiguration config, AppDbContext context)
    {
        _config = config;
        _context = context;
    }

    public async Task<string> ConvertCodeAsync(int specificationId, string prompt, string aiMode)
    {
        var specification = await _context.Specifications.FindAsync(specificationId);
        if (specification == null)
            throw new ArgumentException($"Specification with ID {specificationId} not found.", nameof(specificationId));

        var sourceCode = specification.Code;
        if (string.IsNullOrWhiteSpace(sourceCode))
            throw new ArgumentException("Specification Code cannot be empty.", nameof(specificationId));

        var model = _config["Copilot:Model"] ?? "gpt-5";
        var systemPrompt = BuildSystemPrompt(aiMode);
        var userPrompt = BuildUserPrompt(sourceCode, prompt);

        var options = new CopilotClientOptions
        {
            CliPath = ResolveCliPath(),
            GitHubToken = _config["Copilot:GitHubToken"],
            UseLoggedInUser = string.IsNullOrWhiteSpace(_config["Copilot:GitHubToken"])
        };

        await using var client = new CopilotClient(options);
        await client.StartAsync();

        var sessionConfig = new SessionConfig
        {
            Model = model,
            SystemMessage = new SystemMessageConfig
            {
                Mode = SystemMessageMode.Append,
                Content = systemPrompt
            }
        };

        var providerType = _config["Copilot:Provider:Type"];
        if (!string.IsNullOrWhiteSpace(providerType))
        {
            sessionConfig.Provider = new ProviderConfig
            {
                Type = providerType,
                BaseUrl = _config["Copilot:Provider:BaseUrl"] ?? "",
                ApiKey = _config["Copilot:Provider:ApiKey"] ?? ""
            };
        }

        await using var session = await client.CreateSessionAsync(sessionConfig);
        var done = new TaskCompletionSource();
        var responseText = new StringBuilder();
        Exception? sessionError = null;

        using var subscription = session.On(evt =>
        {
            switch (evt)
            {
                case AssistantMessageEvent msg:
                    if (!string.IsNullOrWhiteSpace(msg.Data.Content))
                    {
                        responseText.Clear();
                        responseText.Append(msg.Data.Content);
                    }
                    break;
                case SessionErrorEvent err:
                    sessionError = new InvalidOperationException(err.Data.Message);
                    break;
                case SessionIdleEvent:
                    done.TrySetResult();
                    break;
            }
        });

        await session.SendAsync(new MessageOptions { Prompt = userPrompt });
        await done.Task;

        if (sessionError != null)
            throw sessionError;

        var converted = responseText.ToString().Trim();
        if (string.IsNullOrWhiteSpace(converted))
            throw new InvalidOperationException("Copilot returned empty response.");

        var record = new ConvertCode
        {
            SpecificationId = specificationId,
            Prompt = prompt ?? "",
            AiMode = aiMode ?? "",
            ConvertedCode = converted,
            CreatedAt = DateTime.UtcNow
        };

        _context.ConvertCodes.Add(record);
        await _context.SaveChangesAsync();

        return converted;
    }

    private static string BuildSystemPrompt(string aiMode)
    {
        var mode = string.IsNullOrWhiteSpace(aiMode) ? "balanced" : aiMode.Trim().ToLowerInvariant();
        return $"You are a code conversion assistant. Mode: {mode}. Return only the converted code.";
    }

    private static string BuildUserPrompt(string sourceCode, string extraPrompt)
    {
        var promptText = string.IsNullOrWhiteSpace(extraPrompt) ? "Convert the following code." : extraPrompt.Trim();
        return $"{promptText}\n\nSource code:\n{sourceCode}";
    }

    private static string ResolveCliPath()
    {
        var baseDir = AppContext.BaseDirectory;
        var arch = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";

        if (OperatingSystem.IsWindows())
        {
            var candidate = Path.Combine(baseDir, "runtimes", $"win-{arch}", "native", "copilot.exe");
            if (File.Exists(candidate))
                return candidate;
        }
        else if (OperatingSystem.IsLinux())
        {
            var candidate = Path.Combine(baseDir, "runtimes", $"linux-{arch}", "native", "copilot");
            if (File.Exists(candidate))
                return candidate;
        }
        else if (OperatingSystem.IsMacOS())
        {
            var candidate = Path.Combine(baseDir, "runtimes", $"osx-{arch}", "native", "copilot");
            if (File.Exists(candidate))
                return candidate;
        }

        return "copilot";
    }

    public async Task<string> CallLMApiAsync(string model, string customPrompt, string sourceCode)
    {
        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Model cannot be empty.", nameof(model));
        if (string.IsNullOrWhiteSpace(customPrompt))
            throw new ArgumentException("CustomPrompt cannot be empty.", nameof(customPrompt));
        if (string.IsNullOrWhiteSpace(sourceCode))
            throw new ArgumentException("SourceCode cannot be empty.", nameof(sourceCode));

        Console.WriteLine($"[CallLMApiAsync] Starting with model: {model}");
        
        try
        {
            var options = new CopilotClientOptions
            {
                CliPath = ResolveCliPath(),
                GitHubToken = _config["Copilot:GitHubToken"],
                UseLoggedInUser = string.IsNullOrWhiteSpace(_config["Copilot:GitHubToken"]),
                Cwd = Directory.GetCurrentDirectory()
            };

            Console.WriteLine($"[CallLMApiAsync] Creating client with CliPath: {options.CliPath}, UseLoggedInUser: {options.UseLoggedInUser}");
            
            await using var client = new CopilotClient(options);
            Console.WriteLine("[CallLMApiAsync] Starting Copilot client...");
            await client.StartAsync();
            var ping = await client.PingAsync("health-check");
            Console.WriteLine($"[CallLMApiAsync] Ping OK: {ping.Message}");
            
            Console.WriteLine($"[CallLMApiAsync] Client started, creating session with model: {model}");

            var sessionConfig = new SessionConfig
            {
                Model = model,
                Streaming = true,
                SystemMessage = new SystemMessageConfig
                {
                    Mode = SystemMessageMode.Append,
                    Content = "You are a helpful code assistant."
                }
            };
            var eventReceived = false;

            var providerType = _config["Copilot:Provider:Type"];
            if (!string.IsNullOrWhiteSpace(providerType))
            {
                sessionConfig.Provider = new ProviderConfig
                {
                    Type = providerType,
                    BaseUrl = _config["Copilot:Provider:BaseUrl"] ?? "",
                    ApiKey = _config["Copilot:Provider:ApiKey"] ?? ""
                };
                Console.WriteLine($"[CallLMApiAsync] Using custom provider: {providerType}");
            }

            await using var session = await client.CreateSessionAsync(sessionConfig);
            Console.WriteLine("[CallLMApiAsync] Session created, sending message...");
            
            var done = new TaskCompletionSource();
            var responseText = new StringBuilder();
            Exception? sessionError = null;
            var syncLock = new object();
            var hasAssistantContent = false;
            var lastContentAt = DateTime.MinValue;
            var receivedEventTypes = new HashSet<string>(StringComparer.Ordinal);
            DateTime? firstEventAt = null;
            DateTime? lastEventAt = null;

            using var subscription = session.On(evt =>
            {
                eventReceived = true;
                firstEventAt ??= DateTime.UtcNow;
                lastEventAt = DateTime.UtcNow;
                var eventType = evt.GetType().Name;
                receivedEventTypes.Add(eventType);
                Console.WriteLine($"[CallLMApiAsync] Event received: {eventType}");

                if (TryExtractTextFromEvent(evt, out var extractedText, out var isDelta))
                {
                    lock (syncLock)
                    {
                        if (isDelta)
                            responseText.Append(extractedText);
                        else
                        {
                            responseText.Clear();
                            responseText.Append(extractedText);
                        }

                        hasAssistantContent = true;
                        lastContentAt = DateTime.UtcNow;
                    }
                    Console.WriteLine($"[CallLMApiAsync] Extracted text from {eventType}, length={extractedText.Length}, isDelta={isDelta}");
                }
                
                switch (evt)
                {
                    case SessionErrorEvent err:
                        Console.WriteLine($"[CallLMApiAsync] Session error: {err.Data.Message}");
                        done.TrySetResult();
                        sessionError = new InvalidOperationException(err.Data.Message);
                        break;
                    case SessionIdleEvent:
                        Console.WriteLine("[CallLMApiAsync] Session idle event received");
                        done.TrySetResult();
                        break;
                    case var pendingEvt when pendingEvt.GetType().Name == "PendingMessagesModifiedEvent":
                        Console.WriteLine("[CallLMApiAsync] Pending messages changed, still waiting for assistant content...");
                        break;
                    default:
                        Console.WriteLine($"[CallLMApiAsync] Other event: {evt.GetType().Name}");
                        break;
                }
            });

            var fullPrompt = $"{customPrompt}\n\nSource Code:\n{sourceCode}";
            Console.WriteLine("[CallLMApiAsync] Sending prompt to session...");
            await session.SendAsync(new MessageOptions
            {
                Prompt = fullPrompt,
                Mode = "immediate"
            });
            
            Console.WriteLine("[CallLMApiAsync] Waiting for response (hard-timeout 120s, idle-window 4s)...");

            var hardTimeoutAt = DateTime.UtcNow.AddSeconds(120);
            var completedByIdleWindow = false;
            var completedByEventIdle = false;

            while (DateTime.UtcNow < hardTimeoutAt)
            {
                if (done.Task.IsCompleted)
                    break;

                var shouldFinishByIdleWindow = false;
                lock (syncLock)
                {
                    shouldFinishByIdleWindow = hasAssistantContent && (DateTime.UtcNow - lastContentAt) >= TimeSpan.FromSeconds(4);
                }

                if (shouldFinishByIdleWindow)
                {
                    completedByIdleWindow = true;
                    Console.WriteLine("[CallLMApiAsync] Finished by idle window after receiving assistant content.");
                    break;
                }

                if (lastEventAt.HasValue && !hasAssistantContent)
                {
                    var eventIdleSeconds = (DateTime.UtcNow - lastEventAt.Value).TotalSeconds;
                    if (eventIdleSeconds >= 4)
                    {
                        completedByEventIdle = true;
                        Console.WriteLine("[CallLMApiAsync] Finished by event idle window without assistant content.");
                        break;
                    }
                }

                if (firstEventAt.HasValue && !hasAssistantContent)
                {
                    var noContentSeconds = (DateTime.UtcNow - firstEventAt.Value).TotalSeconds;
                    if (noContentSeconds >= 20)
                    {
                        var eventSummary = receivedEventTypes.Count == 0
                            ? "none"
                            : string.Join(",", receivedEventTypes.OrderBy(x => x));
                        throw new InvalidOperationException($"LM API returned no assistant content after {noContentSeconds:F0}s. Model: {model}. Received events: {eventSummary}. This model may be unsupported by the current Copilot session.");
                    }
                }

                await Task.Delay(200);
            }

            if (!done.Task.IsCompleted && !completedByIdleWindow && !completedByEventIdle)
            {
                var eventSummary = receivedEventTypes.Count == 0
                    ? "none"
                    : string.Join(",", receivedEventTypes.OrderBy(x => x));
                Console.WriteLine($"[CallLMApiAsync] TIMEOUT! No events received: {eventReceived}. Events: {eventSummary}");
                throw new TimeoutException($"LM API did not respond within 120 seconds. Events received: {eventReceived}. Model: {model}. Received events: {eventSummary}");
            }

            if (sessionError != null)
                throw sessionError;

            if (!hasAssistantContent)
            {
                var history = await session.GetMessagesAsync();
                var recovered = TryRecoverTextFromHistory(history);
                if (!string.IsNullOrWhiteSpace(recovered))
                {
                    Console.WriteLine($"[CallLMApiAsync] Recovered response from session history, length: {recovered.Length}");
                    Console.WriteLine("[CallLMApiAsync] Result Begin");
                    Console.WriteLine(recovered);
                    Console.WriteLine("[CallLMApiAsync] Result End");
                    return recovered;
                }
            }

            var result = responseText.ToString().Trim();
            if (string.IsNullOrWhiteSpace(result))
            {
                var eventSummary = receivedEventTypes.Count == 0
                    ? "none"
                    : string.Join(",", receivedEventTypes.OrderBy(x => x));
                throw new InvalidOperationException($"LM API returned empty response. Model: {model}. Received events: {eventSummary}");
            }

            Console.WriteLine($"[CallLMApiAsync] Success, result length: {result.Length}");
            Console.WriteLine("[CallLMApiAsync] Result Begin");
            Console.WriteLine(result);
            Console.WriteLine("[CallLMApiAsync] Result End");
            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CallLMApiAsync] Exception: {ex.GetType().Name}: {ex.Message}");
            Console.WriteLine($"[CallLMApiAsync] StackTrace: {ex.StackTrace}");
            throw;
        }
    }

    private static bool TryExtractTextFromEvent(object evt, out string text, out bool isDelta)
    {
        text = string.Empty;
        isDelta = false;

        var dataObj = evt.GetType().GetProperty("Data")?.GetValue(evt);
        if (dataObj == null)
            return false;

        var dataType = dataObj.GetType();

        var deltaContent = dataType.GetProperty("DeltaContent")?.GetValue(dataObj) as string;
        if (!string.IsNullOrWhiteSpace(deltaContent))
        {
            text = deltaContent;
            isDelta = true;
            return true;
        }

        var content = dataType.GetProperty("Content")?.GetValue(dataObj) as string;
        if (!string.IsNullOrWhiteSpace(content))
        {
            text = content;
            return true;
        }

        return false;
    }

    private static string TryRecoverTextFromHistory(IReadOnlyList<SessionEvent> history)
    {
        for (var index = history.Count - 1; index >= 0; index--)
        {
            if (TryExtractTextFromEvent(history[index], out var text, out _))
                return text.Trim();
        }

        return string.Empty;
    }
}
