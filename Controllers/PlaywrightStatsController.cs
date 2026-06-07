using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class PlaywrightStatsController : ControllerBase
{
  private readonly AppDbContext _context;
  private static readonly JsonSerializerOptions CaseInsensitiveJsonOptions = new()
  {
    PropertyNameCaseInsensitive = true,
  };
  private static readonly JsonSerializerOptions StoreJsonOptions = new()
  {
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
  };

  private static readonly string[] Scopes =
  {
    "CreateUser",
    "UpdateUserBasic",
    "UpdateUserPassword",
    "DeleteUser",
    "BatchDeleteUsers",
    "SetUserStatus",
    "ListUsers",
    "GetUserDetails",
    "InitUserManagement",
  };
  private static readonly string[] Categories =
  {
    "Syntactic Correctness",
    "API Correctness",
    "Selector Validation",
    "Assertions Correctness",
    "Process Correctness",
    "Coverage Completeness",
  };

  public PlaywrightStatsController(AppDbContext context)
  {
    _context = context;
  }

  [HttpGet]
  public async Task<IActionResult> Get([FromQuery] int? runId = null, [FromQuery] string? reportPath = null)
  {
    try
    {
      if (runId.HasValue)
      {
        var selectedRun = await _context.PlaywrightStatsRuns.AsNoTracking().FirstOrDefaultAsync(run => run.Id == runId.Value);
        if (selectedRun == null)
        {
          return NotFound(new { message = $"Playwright run {runId.Value} not found" });
        }

        return Ok(LoadStoredStats(selectedRun));
      }

      var resolvedPath = ResolveReportPath(reportPath);
      if (resolvedPath == null)
      {
        return NotFound(new
        {
          message = "Playwright report not found",
          hint = "Import a report first or set PLAYWRIGHT_REPORT_PATH / place playwright-report.json in the repo root.",
        });
      }

      var rawJson = ReadTextWithBom(resolvedPath);
      rawJson = rawJson.TrimStart('\uFEFF');
      var attachmentTextByPath = BuildAttachmentTextByPath(resolvedPath);
      var stats = PlaywrightStatsParser.Parse(rawJson, Scopes, Categories, attachmentTextByPath);
      stats.SourceName = Path.GetFileName(resolvedPath);
      stats.SourcePath = resolvedPath;
      stats.ImportedAt = DateTime.UtcNow;

      return Ok(stats);
    }
    catch (Exception ex)
    {
      return Problem(ex.Message);
    }
  }

  [HttpGet("runs")]
  public async Task<IActionResult> GetRuns()
  {
    var runs = await _context.PlaywrightStatsRuns
      .AsNoTracking()
      .OrderByDescending(run => run.ImportedAt)
      .ToListAsync();

    return Ok(runs.Select(BuildRunListItem).ToList());
  }

  [HttpGet("errorCodeDetails")]
  public async Task<IActionResult> GetErrorCodeDetails([FromQuery] int runId)
  {
    var run = await _context.PlaywrightStatsRuns
      .AsNoTracking()
      .Select(r => new { r.Id, r.ErrorCodeDetailsJson })
      .FirstOrDefaultAsync(r => r.Id == runId);

    if (run == null)
    {
      return NotFound(new { message = $"Playwright run {runId} not found" });
    }

    if (string.IsNullOrWhiteSpace(run.ErrorCodeDetailsJson))
    {
      return Ok(new Dictionary<string, object?>());
    }

    try
    {
      var items = JsonSerializer.Deserialize<List<ErrorCodeDetailItemDto>>(run.ErrorCodeDetailsJson, CaseInsensitiveJsonOptions);
      var map = (items ?? new List<ErrorCodeDetailItemDto>())
        .Where(item => !string.IsNullOrWhiteSpace(item.Id))
        .ToDictionary(
          item => item.Id,
          item => (object?)new { errorCodeDetail = item.ErrorCodeDetail, errorDetailPath = item.ErrorDetailPath },
          StringComparer.Ordinal);
      return Ok(map);
    }
    catch
    {
      return Ok(new Dictionary<string, object?>());
    }
  }

  [HttpPost("import")]
  public async Task<IActionResult> Import([FromBody] PlaywrightStatsImportRequest request)
  {
    if (request == null || string.IsNullOrWhiteSpace(request.ReportJson))
    {
      return BadRequest(new { message = "Report JSON is required." });
    }

    PlaywrightStatsResponse stats;
    try
    {
      var payload = JsonSerializer.Deserialize<PlaywrightStatsResponse>(request.ReportJson, CaseInsensitiveJsonOptions);
      if (payload != null && payload.AllCases.Count > 0)
      {
        stats = PlaywrightStatsParser.Rebuild(payload, Scopes, Categories, request.AttachmentTextByPath);
      }
      else
      {
        stats = PlaywrightStatsParser.Parse(request.ReportJson, Scopes, Categories, request.AttachmentTextByPath);
      }
    }
    catch
    {
      stats = PlaywrightStatsParser.Parse(request.ReportJson, Scopes, Categories, request.AttachmentTextByPath);
    }

    var run = new PlaywrightStatsRun
    {
      SourceName = string.IsNullOrWhiteSpace(request.SourceName) ? stats.SourceName ?? "playwright-report.json" : request.SourceName,
      SourcePath = string.IsNullOrWhiteSpace(request.ReportPath) ? string.Empty : NormalizeImportPath(request.ReportPath),
      ImportedAt = DateTime.UtcNow,
      StatsJson = JsonSerializer.Serialize(stats, StoreJsonOptions),
      ErrorCodeDetailsJson = BuildErrorCodeDetailsJson(stats),
    };

    _context.PlaywrightStatsRuns.Add(run);
    await _context.SaveChangesAsync();

    ApplyRunMetadata(stats, run);
    return Ok(stats);
  }

  private static void ApplyRunMetadata(PlaywrightStatsResponse stats, PlaywrightStatsRun run)
  {
    stats.RunId = run.Id;
    stats.SourceName = run.SourceName;
    stats.SourcePath = run.SourcePath;
    stats.ImportedAt = run.ImportedAt;
  }

  private static PlaywrightRunListItemDto BuildRunListItem(PlaywrightStatsRun run)
  {
    return new PlaywrightRunListItemDto
    {
      Id = run.Id,
      SourceName = run.SourceName,
      SourcePath = run.SourcePath,
      ImportedAt = run.ImportedAt,
      Stats = LoadStoredStats(run),
    };
  }

  private static PlaywrightStatsResponse LoadStoredStats(PlaywrightStatsRun run)
  {
    if (!string.IsNullOrWhiteSpace(run.StatsJson))
    {
      try
      {
        var stored = JsonSerializer.Deserialize<PlaywrightStatsResponse>(run.StatsJson, CaseInsensitiveJsonOptions);
        if (stored != null)
        {
          ApplyRunMetadata(stored, run);
          return stored;
        }
      }
      catch
      {
      }

      try
      {
        var attachmentLookup = string.IsNullOrWhiteSpace(run.SourcePath) || !System.IO.File.Exists(run.SourcePath)
          ? null
          : BuildAttachmentTextByPath(run.SourcePath);
        var parsed = PlaywrightStatsParser.Parse(run.StatsJson, Scopes, Categories, attachmentLookup);
        ApplyRunMetadata(parsed, run);
        return parsed;
      }
      catch
      {
      }
    }

    if (string.IsNullOrWhiteSpace(run.SourcePath) || !System.IO.File.Exists(run.SourcePath))
    {
      return new PlaywrightStatsResponse();
    }

    var rawJson = ReadTextWithBom(run.SourcePath).TrimStart('\uFEFF');
    var attachmentTextByPath = BuildAttachmentTextByPath(run.SourcePath);
    var stats = PlaywrightStatsParser.Parse(rawJson, Scopes, Categories, attachmentTextByPath);
    ApplyRunMetadata(stats, run);
    return stats;
  }

  private static string? ResolveReportPath(string? reportPath)
  {
    if (!string.IsNullOrWhiteSpace(reportPath))
    {
      var normalized = NormalizeImportPath(reportPath);
      if (System.IO.File.Exists(normalized))
      {
        return normalized;
      }
    }

    var envPath = Environment.GetEnvironmentVariable("PLAYWRIGHT_REPORT_PATH");
    if (!string.IsNullOrWhiteSpace(envPath))
    {
      var normalized = NormalizeImportPath(envPath);
      if (System.IO.File.Exists(normalized))
      {
        return normalized;
      }
    }

    foreach (var candidate in GetDefaultReportPathCandidates())
    {
      if (System.IO.File.Exists(candidate))
      {
        return candidate;
      }
    }

    return null;
  }

  private static IEnumerable<string> GetDefaultReportPathCandidates()
  {
    var currentDirectory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (currentDirectory != null)
    {
      yield return Path.Combine(currentDirectory.FullName, "playwright-report.json");
      currentDirectory = currentDirectory.Parent;
    }
  }

  private static string ReadTextWithBom(string path)
  {
    return System.IO.File.ReadAllText(path, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
  }

  private static string BuildErrorCodeDetailsJson(PlaywrightStatsResponse stats)
  {
    var details = stats.AllCases
      .Where(item => !string.IsNullOrWhiteSpace(item.ErrorCodeDetail) || !string.IsNullOrWhiteSpace(item.ErrorDetail))
      .Select(item => new
      {
        item.Id,
        ErrorCodeDetail = string.IsNullOrWhiteSpace(item.ErrorCodeDetail) ? item.ErrorDetail : item.ErrorCodeDetail,
        item.ErrorDetailPath,
      })
      .ToList();

    return details.Count == 0 ? string.Empty : JsonSerializer.Serialize(details, StoreJsonOptions);
  }

  private static Dictionary<string, string> BuildAttachmentTextByPath(string reportPath)
  {
    var attachmentTextByPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    var rootDirectory = GetReportRootDirectory(reportPath);
    if (!Directory.Exists(rootDirectory))
    {
      return attachmentTextByPath;
    }

    foreach (var filePath in Directory.EnumerateFiles(rootDirectory, "*.*", SearchOption.AllDirectories))
    {
      var extension = Path.GetExtension(filePath);
      if (!extension.Equals(".md", StringComparison.OrdinalIgnoreCase)
        && !extension.Equals(".txt", StringComparison.OrdinalIgnoreCase)
        && !extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
      {
        continue;
      }

      var text = ReadTextWithBom(filePath);
      foreach (var candidate in GetAttachmentPathCandidates(filePath))
      {
        attachmentTextByPath[candidate] = text;
      }
    }

    return attachmentTextByPath;
  }

  private static string GetReportRootDirectory(string reportPath)
  {
    var normalized = NormalizeImportPath(reportPath);
    return Directory.Exists(normalized) ? normalized : Path.GetDirectoryName(normalized) ?? Directory.GetCurrentDirectory();
  }

  private static string NormalizeImportPath(string path)
  {
    return Path.GetFullPath(path.Replace('/', Path.DirectorySeparatorChar));
  }

  private static IEnumerable<string> GetAttachmentPathCandidates(string path)
  {
    if (string.IsNullOrWhiteSpace(path))
    {
      yield break;
    }

    var normalized = path.Replace('\\', '/').TrimStart('.', '/');
    yield return normalized;
    yield return Path.GetFileName(normalized);
  }
}

public class PlaywrightStatsImportRequest
{
  public string? ReportJson { get; set; }
  public string? ReportPath { get; set; }
  public string? SourceName { get; set; }
  public Dictionary<string, string>? AttachmentTextByPath { get; set; }
}

public class PlaywrightRunListItemDto
{
  public int Id { get; set; }
  public string SourceName { get; set; } = string.Empty;
  public string SourcePath { get; set; } = string.Empty;
  public DateTime ImportedAt { get; set; }
  public PlaywrightStatsResponse Stats { get; set; } = new();
}

internal static class PlaywrightStatsParser
{
  public static PlaywrightStatsResponse Parse(string rawJson, string[] scopes, string[] categories, Dictionary<string, string>? attachmentTextByPath = null)
  {
    using var document = JsonDocument.Parse(rawJson, new JsonDocumentOptions
    {
      AllowTrailingCommas = true,
      CommentHandling = JsonCommentHandling.Skip,
    });

    var cases = ParseCases(document.RootElement, scopes, attachmentTextByPath);
    if (cases.Count == 0)
    {
      cases.AddRange(ParseTopLevelErrors(document.RootElement));
    }

    return BuildResponseFromCases(cases, scopes, categories, GetReportedDuration(document.RootElement));
  }

  public static PlaywrightStatsResponse Rebuild(PlaywrightStatsResponse stats, string[] scopes, string[] categories)
  {
    var rebuilt = BuildResponseFromCases(NormalizeCases(stats.AllCases), scopes, categories, stats.Summary.TotalDuration);
    rebuilt.RunId = stats.RunId;
    rebuilt.SourceName = stats.SourceName;
    rebuilt.SourcePath = stats.SourcePath;
    rebuilt.ImportedAt = stats.ImportedAt;
    rebuilt.GeneratedAt = string.IsNullOrWhiteSpace(stats.GeneratedAt) ? rebuilt.GeneratedAt : stats.GeneratedAt;
    return rebuilt;
  }

  public static PlaywrightStatsResponse Rebuild(PlaywrightStatsResponse stats, string[] scopes, string[] categories, Dictionary<string, string>? attachmentTextByPath)
  {
    var rebuilt = BuildResponseFromCases(NormalizeCases(stats.AllCases, attachmentTextByPath), scopes, categories, stats.Summary.TotalDuration);
    rebuilt.RunId = stats.RunId;
    rebuilt.SourceName = stats.SourceName;
    rebuilt.SourcePath = stats.SourcePath;
    rebuilt.ImportedAt = stats.ImportedAt;
    rebuilt.GeneratedAt = string.IsNullOrWhiteSpace(stats.GeneratedAt) ? rebuilt.GeneratedAt : stats.GeneratedAt;
    return rebuilt;
  }

  private static PlaywrightStatsResponse BuildResponseFromCases(List<TestCaseDto> cases, string[] scopes, string[] categories, long reportedDuration)
  {
    var total = cases.Count;
    var passed = cases.Count(c => c.Status == "passed");
    var failed = cases.Count(c => c.Status == "failed");
    var skipped = cases.Count(c => c.Status == "skipped");
    var passRate = total > 0 ? (int)Math.Round((double)passed / total * 100) : 0;
    var totalDuration = cases.Sum(c => (long)c.Duration);
    if (totalDuration <= 0)
    {
      totalDuration = reportedDuration;
    }

    var scopeMap = new Dictionary<string, List<TestCaseDto>>(StringComparer.OrdinalIgnoreCase);
    foreach (var testCase in cases)
    {
      if (!scopeMap.TryGetValue(testCase.Scope, out var scopeCases))
      {
        scopeCases = new List<TestCaseDto>();
        scopeMap[testCase.Scope] = scopeCases;
      }

      scopeCases.Add(testCase);
    }

    var scopeRows = scopeMap.Select(scopeEntry =>
    {
      var scopeCases = scopeEntry.Value;
      var row = new ScopeRowDto
      {
        Scope = scopeEntry.Key,
        Testcases = scopeCases.Count,
        ExceptionCases = scopeCases.Count(c => c.Status == "failed"),
        NormalCases = scopeCases.Count(c => c.Status == "passed"),
        Skipped = scopeCases.Count(c => c.Status == "skipped"),
      };

      foreach (var category in categories)
      {
        row.SetCategoryScore(category, ScoreCategory(scopeCases, category, scopes));
      }

      return row;
    }).ToList();

    var globalCategoryScores = categories.ToDictionary(
      category => category,
      category => ScoreCategory(cases, category, scopes),
      StringComparer.Ordinal);

    var errorBreakdown = cases
      .Where(c => c.Status == "failed")
      .GroupBy(c => string.IsNullOrWhiteSpace(c.ErrorCategory) ? "Process Correctness" : c.ErrorCategory!, StringComparer.OrdinalIgnoreCase)
      .Select(group => new ErrorBreakdownItemDto
      {
        Category = group.Key,
        Count = group.Count(),
        Cases = group.ToList(),
      })
      .OrderByDescending(item => item.Count)
      .ToList();

    var slowestCases = cases
      .Where(c => c.Duration > 0)
      .OrderByDescending(c => c.Duration)
      .Take(10)
      .ToList();

    var coveredScopes = new HashSet<string>(
      cases.Select(c => c.Scope).Where(scope => !string.Equals(scope, "General", StringComparison.OrdinalIgnoreCase)),
      StringComparer.OrdinalIgnoreCase);

    var uncoveredScopes = scopes.Where(scope => !coveredScopes.Contains(scope)).ToList();

    return new PlaywrightStatsResponse
    {
      GeneratedAt = DateTime.UtcNow.ToString("O"),
      Summary = new SummaryDto
      {
        Total = total,
        Passed = passed,
        Failed = failed,
        Skipped = skipped,
        PassRate = passRate,
        TotalDuration = totalDuration,
        CoveredScopeCount = coveredScopes.Count,
        TotalScopeCount = scopes.Length,
      },
      GlobalCategoryScores = globalCategoryScores,
      ScopeRows = scopeRows,
      ErrorBreakdown = errorBreakdown,
      SlowestCases = slowestCases,
      UncoveredScopes = uncoveredScopes,
      AllCases = cases,
    };
  }

  private static List<TestCaseDto> NormalizeCases(IEnumerable<TestCaseDto> cases, Dictionary<string, string>? attachmentTextByPath = null)
  {
    return cases.Select(testCase => new TestCaseDto
    {
      Id = testCase.Id,
      Title = testCase.Title,
      File = testCase.File,
      Scope = testCase.Scope,
      Status = testCase.Status,
      Duration = testCase.Duration,
      ErrorMessage = testCase.ErrorMessage,
      ErrorCategory = testCase.Status == "failed"
        ? (string.IsNullOrWhiteSpace(testCase.ErrorCategory) ? CategorizeError(testCase.ErrorMessage) : testCase.ErrorCategory)
        : null,
      Retries = testCase.Retries,
      Tags = testCase.Tags ?? new List<string>(),
      Attachments = testCase.Attachments ?? new List<TestCaseAttachmentDto>(),
      PrimaryErrorAttachmentPath = testCase.PrimaryErrorAttachmentPath,
      PrimaryErrorAttachmentName = testCase.PrimaryErrorAttachmentName,
      PrimaryErrorAttachmentContentType = testCase.PrimaryErrorAttachmentContentType,
      ErrorDetail = testCase.ErrorDetail,
      ErrorCodeDetail = string.IsNullOrWhiteSpace(testCase.ErrorCodeDetail)
        ? ResolvePrimaryErrorDetail(testCase.Attachments ?? new List<TestCaseAttachmentDto>(), attachmentTextByPath)
        : testCase.ErrorCodeDetail,
      ErrorDetailPath = testCase.ErrorDetailPath,
    }).ToList();
  }

  private static List<TestCaseDto> ParseCases(JsonElement root, string[] scopes, Dictionary<string, string>? attachmentTextByPath)
  {
    var cases = new List<TestCaseDto>();

    if (root.ValueKind != JsonValueKind.Object)
    {
      return cases;
    }

    if (root.TryGetProperty("files", out var files) && files.ValueKind == JsonValueKind.Array)
    {
      cases.AddRange(ParseFilesReport(files, scopes, attachmentTextByPath));
    }
    else if (root.TryGetProperty("suites", out var suites) && suites.ValueKind == JsonValueKind.Array)
    {
      foreach (var suite in suites.EnumerateArray())
      {
        WalkSuite(suite, cases, string.Empty, scopes, attachmentTextByPath);
      }
    }
    else if (root.TryGetProperty("specs", out _))
    {
      WalkSuite(root, cases, string.Empty, scopes, attachmentTextByPath);
    }

    return cases;
  }

  private static List<TestCaseDto> ParseFilesReport(JsonElement files, string[] scopes, Dictionary<string, string>? attachmentTextByPath)
  {
    var cases = new List<TestCaseDto>();

    foreach (var fileEntry in files.EnumerateArray())
    {
      var fileName = GetString(fileEntry, "fileName");
      if (string.IsNullOrWhiteSpace(fileName))
      {
        fileName = GetString(fileEntry, "file");
      }

      if (string.IsNullOrWhiteSpace(fileName))
      {
        fileName = GetString(fileEntry, "path");
      }

      if (!fileEntry.TryGetProperty("tests", out var tests) || tests.ValueKind != JsonValueKind.Array)
      {
        continue;
      }

      foreach (var test in tests.EnumerateArray())
      {
        var testTitle = GetString(test, "title");
        var testPath = GetStringArray(test, "path");
        var scopeSource = string.Join(" ", new[] { fileName, string.Join(" ", testPath), testTitle }.Where(value => !string.IsNullOrWhiteSpace(value)));
        var scope = InferScope(scopeSource, scopes);

        var results = TryGetArray(test, "results");
        var firstResult = results.Length > 0 ? results[0] : default;
        var errorMessage = ExtractErrorMessage(test, results, testTitle, attachmentTextByPath);
        var attachments = CollectAttachments(test, results);
        var primaryAttachment = PickPrimaryErrorAttachment(attachments);

        var ok = test.TryGetProperty("ok", out var okElement) && okElement.ValueKind == JsonValueKind.True;
        var outcome = GetString(test, "outcome");
        var resultStatus = GetString(firstResult, "status");

        var status = ok
          ? "passed"
          : string.Equals(outcome, "skipped", StringComparison.OrdinalIgnoreCase) || string.Equals(resultStatus, "skipped", StringComparison.OrdinalIgnoreCase)
            ? "skipped"
            : "failed";

        var duration = GetInt(test, "duration");
        if (duration <= 0)
        {
          duration = GetInt(firstResult, "duration");
        }

        var file = GetString(test, "file");
        if (string.IsNullOrWhiteSpace(file))
        {
          file = GetStringNested(test, "location", "file");
        }

        if (string.IsNullOrWhiteSpace(file))
        {
          file = fileName;
        }

        var testId = GetString(test, "testId");
        if (string.IsNullOrWhiteSpace(testId))
        {
          testId = GetString(test, "id");
        }

        if (string.IsNullOrWhiteSpace(testId))
        {
          testId = $"case-{Guid.NewGuid():N}";
        }

        cases.Add(new TestCaseDto
        {
          Id = testId,
          Title = string.IsNullOrWhiteSpace(testTitle) ? "Unnamed" : testTitle,
          File = file,
          Scope = scope,
          Status = status,
          Duration = duration,
          ErrorMessage = errorMessage,
          ErrorCategory = status == "failed" ? CategorizeError(errorMessage) : null,
          Retries = Math.Max(results.Length - 1, 0),
          Tags = ExtractTags(testTitle),
          Attachments = attachments,
          PrimaryErrorAttachmentPath = primaryAttachment?.Path,
          PrimaryErrorAttachmentName = primaryAttachment?.Name,
          PrimaryErrorAttachmentContentType = primaryAttachment?.ContentType,
          ErrorDetail = ResolvePrimaryErrorDetail(attachments, attachmentTextByPath),
          ErrorCodeDetail = ResolvePrimaryErrorDetail(attachments, attachmentTextByPath),
          ErrorDetailPath = primaryAttachment?.Path,
        });
      }
    }

    return cases;
  }

  private static List<string> GetStringArray(JsonElement parent, string propertyName)
  {
    if (!parent.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array)
    {
      return new List<string>();
    }

    var values = new List<string>();
    foreach (var item in array.EnumerateArray())
    {
      if (item.ValueKind == JsonValueKind.String)
      {
        var value = item.GetString();
        if (!string.IsNullOrWhiteSpace(value))
        {
          values.Add(value);
        }
      }
    }

    return values;
  }

  private static JsonElement[] TryGetArray(JsonElement parent, string propertyName)
  {
    if (!parent.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array)
    {
      return Array.Empty<JsonElement>();
    }

    return array.EnumerateArray().ToArray();
  }

  private static string GetStringNested(JsonElement parent, string objectPropertyName, string nestedPropertyName)
  {
    if (!parent.TryGetProperty(objectPropertyName, out var nested) || nested.ValueKind != JsonValueKind.Object)
    {
      return string.Empty;
    }

    return GetString(nested, nestedPropertyName);
  }

  private static List<TestCaseDto> ParseTopLevelErrors(JsonElement root)
  {
    var cases = new List<TestCaseDto>();

    if (!root.TryGetProperty("errors", out var errors) || errors.ValueKind != JsonValueKind.Array)
    {
      return cases;
    }

    var index = 1;
    foreach (var error in errors.EnumerateArray())
    {
      var message = ValueToText(error);
      var stack = GetPropertyText(error, "stack");
      var file = ExtractFilePath(stack);

      cases.Add(new TestCaseDto
      {
        Id = $"error-{index++}",
        Title = string.IsNullOrWhiteSpace(message) ? "Playwright runtime error" : message.Split('\n')[0],
        File = file,
        Scope = "General",
        Status = "failed",
        Duration = 0,
        ErrorMessage = string.IsNullOrWhiteSpace(message) ? stack : message,
        ErrorCategory = CategorizeError(message),
        Retries = 0,
        Tags = new List<string>(),
        Attachments = new List<TestCaseAttachmentDto>(),
        PrimaryErrorAttachmentPath = null,
        PrimaryErrorAttachmentName = null,
        PrimaryErrorAttachmentContentType = null,
        ErrorDetail = null,
        ErrorCodeDetail = null,
        ErrorDetailPath = null,
      });
    }

    return cases;
  }

  private static void WalkSuite(JsonElement suite, List<TestCaseDto> cases, string parentScope, string[] scopes, Dictionary<string, string>? attachmentTextByPath)
  {
    var suiteTitle = GetString(suite, "title");
    var inferredScope = InferScope(suiteTitle, scopes);
    var scopeHint = inferredScope != "General" ? inferredScope : parentScope;

    if (suite.TryGetProperty("specs", out var specs) && specs.ValueKind == JsonValueKind.Array)
    {
      foreach (var spec in specs.EnumerateArray())
      {
        cases.Add(ParseSpec(spec, suite, scopeHint, scopes, attachmentTextByPath));
      }
    }

    if (suite.TryGetProperty("suites", out var childSuites) && childSuites.ValueKind == JsonValueKind.Array)
    {
      foreach (var childSuite in childSuites.EnumerateArray())
      {
        WalkSuite(childSuite, cases, scopeHint, scopes, attachmentTextByPath);
      }
    }
  }

  private static TestCaseDto ParseSpec(JsonElement spec, JsonElement suite, string scopeHint, string[] scopes, Dictionary<string, string>? attachmentTextByPath)
  {
    var specTitle = GetString(spec, "title");
    var specScope = InferScope(specTitle, scopes);
    var scope = specScope != "General" ? specScope : (!string.IsNullOrWhiteSpace(scopeHint) ? scopeHint : "General");

    var test = TryGetFirstArrayItem(spec, "tests", out var testItem) ? testItem : default;
    var result = TryGetFirstArrayItem(test, "results", out var resultItem) ? resultItem : default;
    var errorMessage = ExtractErrorMessage(test, TryGetArray(test, "results"), specTitle, attachmentTextByPath);
    var results = TryGetArray(test, "results");
    var attachments = CollectAttachments(test, results);
    var primaryAttachment = PickPrimaryErrorAttachment(attachments);

    var specOk = spec.TryGetProperty("ok", out var okElement) && okElement.ValueKind == JsonValueKind.True;
    var testStatus = GetString(test, "status");
    var resultStatus = GetString(result, "status");

    var status = specOk
      ? "passed"
      : string.Equals(testStatus, "skipped", StringComparison.OrdinalIgnoreCase) || string.Equals(resultStatus, "skipped", StringComparison.OrdinalIgnoreCase)
        ? "skipped"
        : "failed";

    var file = GetString(spec, "file");
    if (string.IsNullOrWhiteSpace(file))
    {
      file = GetString(suite, "file");
    }

    var duration = GetInt(result, "duration");
    var id = GetString(spec, "id");
    if (string.IsNullOrWhiteSpace(id))
    {
      id = $"case-{Guid.NewGuid():N}";
    }

    return new TestCaseDto
    {
      Id = id,
      Title = string.IsNullOrWhiteSpace(specTitle) ? "Unnamed" : specTitle,
      File = file,
      Scope = scope,
      Status = status,
      Duration = duration,
      ErrorMessage = errorMessage,
      ErrorCategory = status == "failed" ? CategorizeError(errorMessage) : null,
      Retries = GetArrayLength(spec, "tests") - 1,
      Tags = ExtractTags(specTitle),
      Attachments = attachments,
      PrimaryErrorAttachmentPath = primaryAttachment?.Path,
      PrimaryErrorAttachmentName = primaryAttachment?.Name,
      PrimaryErrorAttachmentContentType = primaryAttachment?.ContentType,
      ErrorDetail = ResolvePrimaryErrorDetail(attachments, attachmentTextByPath),
      ErrorCodeDetail = ResolvePrimaryErrorDetail(attachments, attachmentTextByPath),
      ErrorDetailPath = primaryAttachment?.Path,
    };
  }
  private static bool TryGetFirstArrayItem(JsonElement parent, string propertyName, out JsonElement item)
  {
    item = default;
    if (!parent.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array)
    {
      return false;
    }

    foreach (var arrayItem in array.EnumerateArray())
    {
      item = arrayItem;
      return true;
    }

    return false;
  }

  private static bool TryGetObjectProperty(JsonElement parent, string propertyName, out JsonElement item)
  {
    item = default;

    if (!parent.ValueKind.Equals(JsonValueKind.Object) || !parent.TryGetProperty(propertyName, out var value))
    {
      return false;
    }

    item = value;
    return true;
  }

  private static int GetArrayLength(JsonElement parent, string propertyName)
  {
    if (!parent.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array)
    {
      return 0;
    }

    return array.GetArrayLength();
  }

  private static int GetInt(JsonElement element, string propertyName)
  {
    if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propertyName, out var value))
    {
      return 0;
    }

    return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var intValue) ? intValue : 0;
  }

  private static string GetString(JsonElement element, string propertyName)
  {
    if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propertyName, out var value))
    {
      return string.Empty;
    }

    return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
  }

  private static string GetText(JsonElement element, string propertyName)
  {
    if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propertyName, out var value))
    {
      return string.Empty;
    }

    return value.ValueKind switch
    {
      JsonValueKind.String => value.GetString() ?? string.Empty,
      JsonValueKind.Number => value.ToString(),
      JsonValueKind.True => "true",
      JsonValueKind.False => "false",
      _ => string.Empty,
    };
  }

  private static string ExtractErrorMessage(JsonElement test, JsonElement[] results, string title, Dictionary<string, string>? attachmentTextByPath)
  {
    var candidates = new List<string>
    {
    };

    foreach (var result in results)
    {
      candidates.Add(GetPropertyText(result, "error"));
      candidates.Add(GetArrayText(result, "errors"));
      candidates.Add(GetPropertyText(result, "stack"));
      candidates.Add(GetPropertyText(result, "output"));
      candidates.Add(GetPropertyText(result, "stderr"));
      candidates.Add(GetPropertyText(result, "stdout"));

      if (attachmentTextByPath != null && result.TryGetProperty("attachments", out var resultAttachments) && resultAttachments.ValueKind == JsonValueKind.Array)
      {
        foreach (var attachment in resultAttachments.EnumerateArray())
        {
          var attachmentText = ResolveAttachmentText(attachment, attachmentTextByPath);
          if (!string.IsNullOrWhiteSpace(attachmentText))
          {
            candidates.Add(attachmentText);
          }
        }
      }
    }

    candidates.Add(GetPropertyText(test, "error"));
    candidates.Add(GetArrayText(test, "errors"));
    candidates.Add(GetPropertyText(test, "errorMessage"));
    candidates.Add(GetPropertyText(test, "stack"));
    candidates.Add(GetPropertyText(test, "stderr"));
    candidates.Add(GetPropertyText(test, "stdout"));

    if (attachmentTextByPath != null && test.TryGetProperty("attachments", out var testAttachments) && testAttachments.ValueKind == JsonValueKind.Array)
    {
      foreach (var attachment in testAttachments.EnumerateArray())
      {
        var attachmentText = ResolveAttachmentText(attachment, attachmentTextByPath);
        if (!string.IsNullOrWhiteSpace(attachmentText))
        {
          candidates.Add(attachmentText);
        }
      }
    }

    var filtered = candidates
      .Select(text => text.Trim())
      .Where(text => !string.IsNullOrWhiteSpace(text) && !string.Equals(text, title?.Trim(), StringComparison.Ordinal))
      .OrderByDescending(text => ScoreErrorText(text, title))
      .ToList();

    return filtered.FirstOrDefault() ?? GetPropertyText(test, "errorMessage").Trim();
  }

  private static string GetArrayText(JsonElement element, string propertyName)
  {
    if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Array)
    {
      return string.Empty;
    }

    var texts = value.EnumerateArray()
      .Select(ValueToText)
      .Where(text => !string.IsNullOrWhiteSpace(text))
      .ToArray();

    return texts.Length == 0 ? string.Empty : string.Join("\n", texts);
  }

  private static string GetPropertyText(JsonElement element, string propertyName)
  {
    if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(propertyName, out var value))
    {
      return string.Empty;
    }

    return ValueToText(value);
  }

  private static List<TestCaseAttachmentDto> CollectAttachments(JsonElement test, JsonElement[] results)
  {
    var attachments = new List<TestCaseAttachmentDto>();

    void AddAttachment(JsonElement attachment)
    {
      var path = GetString(attachment, "path").Replace('\\', '/');
      if (string.IsNullOrWhiteSpace(path))
      {
        return;
      }

      var name = GetString(attachment, "name");
      var contentType = GetString(attachment, "contentType");

      if (attachments.Any(item => string.Equals(item.Path, path, StringComparison.OrdinalIgnoreCase)
        && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
      {
        return;
      }

      attachments.Add(new TestCaseAttachmentDto
      {
        Name = name,
        Path = path,
        ContentType = contentType,
      });
    }

    foreach (var result in results)
    {
      if (!result.TryGetProperty("attachments", out var resultAttachments) || resultAttachments.ValueKind != JsonValueKind.Array)
      {
        continue;
      }

      foreach (var attachment in resultAttachments.EnumerateArray())
      {
        AddAttachment(attachment);
      }
    }

    if (test.TryGetProperty("attachments", out var testAttachments) && testAttachments.ValueKind == JsonValueKind.Array)
    {
      foreach (var attachment in testAttachments.EnumerateArray())
      {
        AddAttachment(attachment);
      }
    }

    return attachments;
  }

  private static TestCaseAttachmentDto? PickPrimaryErrorAttachment(List<TestCaseAttachmentDto> attachments)
  {
    if (attachments.Count == 0)
    {
      return null;
    }

    return attachments.FirstOrDefault(item => Regex.IsMatch(item.Name, "error-context", RegexOptions.IgnoreCase))
      ?? attachments.FirstOrDefault(item => Regex.IsMatch(item.ContentType, "markdown|text/plain", RegexOptions.IgnoreCase))
      ?? attachments.FirstOrDefault(item => item.Path.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
      ?? attachments[0];
  }

  private static string? ResolvePrimaryErrorDetail(List<TestCaseAttachmentDto> attachments, Dictionary<string, string>? attachmentTextByPath)
  {
    if (attachments.Count == 0 || attachmentTextByPath == null)
    {
      return null;
    }

    var primaryAttachment = PickPrimaryErrorAttachment(attachments);
    if (primaryAttachment == null)
    {
      return null;
    }

    foreach (var candidate in GetAttachmentPathCandidates(primaryAttachment.Path))
    {
      if (!attachmentTextByPath.TryGetValue(candidate, out var attachmentText) || string.IsNullOrWhiteSpace(attachmentText))
      {
        continue;
      }

      if (Regex.IsMatch(primaryAttachment.ContentType, "markdown|text/plain", RegexOptions.IgnoreCase)
        || primaryAttachment.Path.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
      {
        return ExtractErrorDetailsFromMarkdown(attachmentText);
      }

      return attachmentText.Trim();
    }

    return null;
  }

  private static string? ResolveAttachmentText(JsonElement attachment, Dictionary<string, string> attachmentTextByPath)
  {
    var path = GetString(attachment, "path");
    if (string.IsNullOrWhiteSpace(path))
    {
      return null;
    }

    foreach (var candidate in GetAttachmentPathCandidates(path))
    {
      if (!attachmentTextByPath.TryGetValue(candidate, out var attachmentText) || string.IsNullOrWhiteSpace(attachmentText))
      {
        continue;
      }

      var contentType = GetString(attachment, "contentType");
      if (Regex.IsMatch(contentType, "markdown|text/plain", RegexOptions.IgnoreCase)
        || path.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
      {
        return ExtractErrorDetailsFromMarkdown(attachmentText);
      }

      return attachmentText.Trim();
    }

    return null;
  }

  private static string ExtractErrorDetailsFromMarkdown(string markdown)
  {
    var text = markdown.Replace("\r\n", "\n");
    var match = Regex.Match(text, "# Error details\\s*([\\s\\S]*?)(?:\\n# [^\\n]+\\s*|\\s*$)", RegexOptions.IgnoreCase);
    return (match.Success ? match.Groups[1].Value : text).Trim();
  }

  private static IEnumerable<string> GetAttachmentPathCandidates(string path)
  {
    if (string.IsNullOrWhiteSpace(path))
    {
      yield break;
    }

    var normalized = path.Replace('\\', '/').TrimStart('.', '/').ToLowerInvariant();
    yield return normalized;

    var index = 0;
    while (index < normalized.Length)
    {
      var slashIndex = normalized.IndexOf('/', index);
      if (slashIndex < 0)
      {
        break;
      }

      var suffix = normalized[(slashIndex + 1)..];
      if (!string.IsNullOrWhiteSpace(suffix))
      {
        yield return suffix;
      }

      index = slashIndex + 1;
    }

    var dataIndex = normalized.IndexOf("data/", StringComparison.OrdinalIgnoreCase);
    if (dataIndex >= 0)
    {
      yield return normalized[dataIndex..];
    }

    var testResultsIndex = normalized.IndexOf("test-results/", StringComparison.OrdinalIgnoreCase);
    if (testResultsIndex >= 0)
    {
      yield return normalized[testResultsIndex..];
    }

    var fileName = Path.GetFileName(normalized);
    if (!string.IsNullOrWhiteSpace(fileName))
    {
      yield return fileName;
    }
  }

  private static IEnumerable<string> GetDefaultReportPathCandidates()
  {
    var currentDirectory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (currentDirectory != null)
    {
      yield return Path.Combine(currentDirectory.FullName, "playwright-report.json");
      currentDirectory = currentDirectory.Parent;
    }
  }

  private static string ValueToText(JsonElement value)
  {
    return value.ValueKind switch
    {
      JsonValueKind.String => value.GetString() ?? string.Empty,
      JsonValueKind.Number => value.ToString(),
      JsonValueKind.True => "true",
      JsonValueKind.False => "false",
      JsonValueKind.Object => ValueToTextObject(value),
      JsonValueKind.Array => string.Join("\n", value.EnumerateArray().Select(ValueToText).Where(text => !string.IsNullOrWhiteSpace(text))),
      _ => string.Empty,
    };
  }

  private static string ValueToTextObject(JsonElement value)
  {
    var parts = new List<string>();

    var message = GetText(value, "message");
    if (!string.IsNullOrWhiteSpace(message))
    {
      parts.Add(message);
    }

    var val = GetText(value, "value");
    if (!string.IsNullOrWhiteSpace(val))
    {
      parts.Add(val);
    }

    var stack = GetText(value, "stack");
    if (!string.IsNullOrWhiteSpace(stack))
    {
      parts.Add(stack);
    }

    if (value.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array)
    {
      foreach (var item in errors.EnumerateArray())
      {
        var text = ValueToText(item);
        if (!string.IsNullOrWhiteSpace(text))
        {
          parts.Add(text);
        }
      }
    }

    return string.Join("\n", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
  }

  private static int ScoreErrorText(string text, string? title)
  {
    var score = text.Length;
    if (Regex.IsMatch(text, "error|assert|timeout|fail|stack|expect|selector|locator|referenceerror|typeerror", RegexOptions.IgnoreCase))
    {
      score += 200;
    }

    if (text.Contains('\n'))
    {
      score += 100;
    }

    if (!string.IsNullOrWhiteSpace(title) && string.Equals(text.Trim(), title.Trim(), StringComparison.Ordinal))
    {
      score -= 500;
    }

    return score;
  }

  private static string InferScope(string? title, string[] scopes)
  {
    if (string.IsNullOrWhiteSpace(title))
    {
      return "General";
    }

    var lower = title.ToLowerInvariant();
    // Longest-first so "BatchDeleteUsers" is matched before "DeleteUser" which it contains.
    foreach (var scope in scopes.OrderByDescending(s => s.Length))
    {
      if (lower.Contains(scope.ToLowerInvariant()))
      {
        return scope;
      }
    }

    return "General";
  }

  private static string CategorizeError(string? message)
  {
    if (string.IsNullOrWhiteSpace(message))
    {
      return "Coverage Completeness";
    }

    var patterns = new (string Category, Regex[] Patterns)[]
    {
      ("Syntactic Correctness", new[]
      {
        new Regex("SyntaxError", RegexOptions.IgnoreCase),
        new Regex("unexpected token", RegexOptions.IgnoreCase),
        new Regex("is not defined", RegexOptions.IgnoreCase),
        new Regex("cannot read propert", RegexOptions.IgnoreCase),
        new Regex("undefined is not", RegexOptions.IgnoreCase),
        new Regex("null is not", RegexOptions.IgnoreCase),
        new Regex("ReferenceError", RegexOptions.IgnoreCase),
        new Regex("cannot use import statement", RegexOptions.IgnoreCase),
        new Regex("unterminated string", RegexOptions.IgnoreCase),
        new Regex("invalid regular expression", RegexOptions.IgnoreCase),
        new Regex("parsing error", RegexOptions.IgnoreCase),
        new Regex("TS\\d{4}", RegexOptions.IgnoreCase),
      }),
      ("API Correctness", new[]
      {
        new Regex("is not a function", RegexOptions.IgnoreCase),
        new Regex("method.*not.*exist", RegexOptions.IgnoreCase),
        new Regex("No such method", RegexOptions.IgnoreCase),
        new Regex("unknown method", RegexOptions.IgnoreCase),
        new Regex("page\\.\\w+.*is not", RegexOptions.IgnoreCase),
        new Regex("browser\\.\\w+.*is not", RegexOptions.IgnoreCase),
        new Regex("context\\.\\w+.*is not", RegexOptions.IgnoreCase),
        new Regex("locator\\.\\w+.*is not", RegexOptions.IgnoreCase),
        new Regex("expect\\.to[A-Za-z]+ is not a function", RegexOptions.IgnoreCase),
      }),
      ("Selector Validation", new[]
      {
        new Regex("locator\\(", RegexOptions.IgnoreCase),
        new Regex("css selector", RegexOptions.IgnoreCase),
        new Regex("xpath", RegexOptions.IgnoreCase),
        new Regex("getByRole", RegexOptions.IgnoreCase),
        new Regex("getByText", RegexOptions.IgnoreCase),
        new Regex("getByLabel", RegexOptions.IgnoreCase),
        new Regex("getByPlaceholder", RegexOptions.IgnoreCase),
        new Regex("data-testid", RegexOptions.IgnoreCase),
        new Regex("nth\\(\\d+\\)", RegexOptions.IgnoreCase),
        new Regex("aria-", RegexOptions.IgnoreCase),
        new Regex("waiting for selector", RegexOptions.IgnoreCase),
        new Regex("strict mode violation", RegexOptions.IgnoreCase),
        new Regex("element.*not found", RegexOptions.IgnoreCase),
        new Regex("no element.*matches", RegexOptions.IgnoreCase),
        new Regex("resolved to 0 elements", RegexOptions.IgnoreCase),
        new Regex("resolved to \\d+ elements", RegexOptions.IgnoreCase),
        new Regex("selector.*did not match", RegexOptions.IgnoreCase),
      }),
      ("Assertions Correctness", new[]
      {
        new Regex("AssertionError", RegexOptions.IgnoreCase),
        new Regex("expect\\(", RegexOptions.IgnoreCase),
        new Regex("toHaveText", RegexOptions.IgnoreCase),
        new Regex("toBeVisible", RegexOptions.IgnoreCase),
        new Regex("toEqual", RegexOptions.IgnoreCase),
        new Regex("toBe\\b", RegexOptions.IgnoreCase),
        new Regex("toContain", RegexOptions.IgnoreCase),
        new Regex("toHaveValue", RegexOptions.IgnoreCase),
        new Regex("toHaveCount", RegexOptions.IgnoreCase),
        new Regex("Expected.*received", RegexOptions.IgnoreCase),
        new Regex("expected.*but got", RegexOptions.IgnoreCase),
        new Regex("expected.*to", RegexOptions.IgnoreCase),
        new Regex("missing assertion", RegexOptions.IgnoreCase),
        new Regex("assertion.*missing", RegexOptions.IgnoreCase),
        new Regex("postcondition", RegexOptions.IgnoreCase),
        new Regex("should assert", RegexOptions.IgnoreCase),
      }),
      ("Process Correctness", new[]
      {
        new Regex("TimeoutError", RegexOptions.IgnoreCase),
        new Regex("timeout.*exceeded", RegexOptions.IgnoreCase),
        new Regex("navigation.*failed", RegexOptions.IgnoreCase),
        new Regex("net::", RegexOptions.IgnoreCase),
        new Regex("ERR_", RegexOptions.IgnoreCase),
        new Regex("page.*closed", RegexOptions.IgnoreCase),
        new Regex("context.*closed", RegexOptions.IgnoreCase),
        new Regex("Target.*closed", RegexOptions.IgnoreCase),
        new Regex("connection.*refused", RegexOptions.IgnoreCase),
        new Regex("ECONNREFUSED", RegexOptions.IgnoreCase),
        new Regex("did not finish", RegexOptions.IgnoreCase),
        new Regex("race condition", RegexOptions.IgnoreCase),
        new Regex("sequence", RegexOptions.IgnoreCase),
        new Regex("order of steps", RegexOptions.IgnoreCase),
        new Regex("given[- ]when[- ]then", RegexOptions.IgnoreCase),
        new Regex("precondition.*not met", RegexOptions.IgnoreCase),
      }),
      ("Coverage Completeness", new[]
      {
        new Regex("skip", RegexOptions.IgnoreCase),
        new Regex("todo", RegexOptions.IgnoreCase),
        new Regex("fixme", RegexOptions.IgnoreCase),
        new Regex("not implemented", RegexOptions.IgnoreCase),
        new Regex("pending", RegexOptions.IgnoreCase),
        new Regex("wip", RegexOptions.IgnoreCase),
        new Regex("no tests found", RegexOptions.IgnoreCase),
        new Regex("no test found", RegexOptions.IgnoreCase),
        new Regex("did not match any test", RegexOptions.IgnoreCase),
        new Regex("uncovered", RegexOptions.IgnoreCase),
        new Regex("missing scenario", RegexOptions.IgnoreCase),
        new Regex("exception scenario.*missing", RegexOptions.IgnoreCase),
        new Regex("happy path.*missing", RegexOptions.IgnoreCase),
        new Regex("coverage.*incomplete", RegexOptions.IgnoreCase),
        new Regex("precondition.*violation", RegexOptions.IgnoreCase),
      }),
    };

    foreach (var (category, categoryPatterns) in patterns)
    {
      if (categoryPatterns.Any(pattern => pattern.IsMatch(message)))
      {
        return category;
      }
    }

    return "Process Correctness";
  }

  private static string ExtractFilePath(string? stack)
  {
    if (string.IsNullOrWhiteSpace(stack))
    {
      return string.Empty;
    }

    var match = Regex.Match(stack, @"([A-Za-z]:\\[^:\r\n]+\.(?:ts|tsx|js|jsx))(?:\:\d+\:\d+)?");
    if (match.Success)
    {
      return match.Groups[1].Value;
    }

    return string.Empty;
  }

  private static long GetReportedDuration(JsonElement root)
  {
    if (!root.TryGetProperty("stats", out var stats) || stats.ValueKind != JsonValueKind.Object)
    {
      return 0;
    }

    if (!stats.TryGetProperty("duration", out var duration) || duration.ValueKind != JsonValueKind.Number)
    {
      return 0;
    }

    return duration.TryGetInt64(out var longValue) ? longValue : 0;
  }

  private static List<string> ExtractTags(string title)
  {
    if (string.IsNullOrWhiteSpace(title))
    {
      return new List<string>();
    }

    return Regex.Matches(title, "@\\w+").Select(match => match.Value).ToList();
  }

  private static int ScoreCategory(IEnumerable<TestCaseDto> cases, string category, string[] scopes)
  {
    var caseList = cases.ToList();

    if (string.Equals(category, "Coverage Completeness", StringComparison.OrdinalIgnoreCase))
    {
      var coveredScopes = new HashSet<string>(
        caseList.Select(c => c.Scope).Where(scope => !string.Equals(scope, "General", StringComparison.OrdinalIgnoreCase)),
        StringComparer.OrdinalIgnoreCase);

      return scopes.Length == 0 ? 100 : (int)Math.Round((double)coveredScopes.Count / scopes.Length * 100);
    }

    var relevant = caseList.Where(c => !string.Equals(c.Status, "skipped", StringComparison.OrdinalIgnoreCase)).ToList();
    if (!relevant.Any())
    {
      return 0;
    }

    var failedInCategory = relevant.Count(c =>
      string.Equals(c.Status, "failed", StringComparison.OrdinalIgnoreCase) &&
      string.Equals(c.ErrorCategory, category, StringComparison.OrdinalIgnoreCase));

    return (int)Math.Round((double)(relevant.Count - failedInCategory) / relevant.Count * 100);
  }
}

public class PlaywrightStatsResponse
{
  public int? RunId { get; set; }
  public string? SourceName { get; set; }
  public string? SourcePath { get; set; }
  public DateTime? ImportedAt { get; set; }
  public string GeneratedAt { get; set; } = string.Empty;
  public SummaryDto Summary { get; set; } = new();
  public Dictionary<string, int> GlobalCategoryScores { get; set; } = new(StringComparer.Ordinal);
  public List<ScopeRowDto> ScopeRows { get; set; } = new();
  public List<ErrorBreakdownItemDto> ErrorBreakdown { get; set; } = new();
  public List<TestCaseDto> SlowestCases { get; set; } = new();
  public List<string> UncoveredScopes { get; set; } = new();
  public List<TestCaseDto> AllCases { get; set; } = new();
}

public class SummaryDto
{
  public int Total { get; set; }
  public int Passed { get; set; }
  public int Failed { get; set; }
  public int Skipped { get; set; }
  public int PassRate { get; set; }
  public long TotalDuration { get; set; }
  public int CoveredScopeCount { get; set; }
  public int TotalScopeCount { get; set; }
}

public class ScopeRowDto
{
  public string Scope { get; set; } = string.Empty;
  public int Testcases { get; set; }
  public int ExceptionCases { get; set; }
  public int NormalCases { get; set; }
  public int Skipped { get; set; }

  [JsonPropertyName("Syntactic Correctness")]
  public int SyntacticCorrectness { get; set; }

  [JsonPropertyName("API Correctness")]
  public int ApiCorrectness { get; set; }

  [JsonPropertyName("Selector Validation")]
  public int SelectorValidation { get; set; }

  [JsonPropertyName("Assertions Correctness")]
  public int AssertionsCorrectness { get; set; }

  [JsonPropertyName("Process Correctness")]
  public int ProcessCorrectness { get; set; }

  [JsonPropertyName("Coverage Completeness")]
  public int CoverageCompleteness { get; set; }

  public void SetCategoryScore(string category, int score)
  {
    switch (category)
    {
      case "Syntactic Correctness":
        SyntacticCorrectness = score;
        break;
      case "API Correctness":
        ApiCorrectness = score;
        break;
      case "Selector Validation":
        SelectorValidation = score;
        break;
      case "Assertions Correctness":
        AssertionsCorrectness = score;
        break;
      case "Process Correctness":
        ProcessCorrectness = score;
        break;
      case "Coverage Completeness":
        CoverageCompleteness = score;
        break;
    }
  }
}

public class ErrorBreakdownItemDto
{
  public string Category { get; set; } = string.Empty;
  public int Count { get; set; }
  public List<TestCaseDto> Cases { get; set; } = new();
}

public class TestCaseDto
{
  public string Id { get; set; } = string.Empty;
  public string Title { get; set; } = string.Empty;
  public string File { get; set; } = string.Empty;
  public string Scope { get; set; } = string.Empty;
  public string Status { get; set; } = string.Empty;
  public int Duration { get; set; }
  public string ErrorMessage { get; set; } = string.Empty;
  public string? ErrorCategory { get; set; }
  public int Retries { get; set; }
  public List<string> Tags { get; set; } = new();
  public List<TestCaseAttachmentDto> Attachments { get; set; } = new();
  public string? PrimaryErrorAttachmentPath { get; set; }
  public string? PrimaryErrorAttachmentName { get; set; }
  public string? PrimaryErrorAttachmentContentType { get; set; }
  public string? ErrorDetail { get; set; }
  public string? ErrorCodeDetail { get; set; }
  public string? ErrorDetailPath { get; set; }
}

public class TestCaseAttachmentDto
{
  public string Name { get; set; } = string.Empty;
  public string Path { get; set; } = string.Empty;
  public string ContentType { get; set; } = string.Empty;
}

public class ErrorCodeDetailItemDto
{
  public string Id { get; set; } = string.Empty;
  public string? ErrorCodeDetail { get; set; }
  public string? ErrorDetailPath { get; set; }
}