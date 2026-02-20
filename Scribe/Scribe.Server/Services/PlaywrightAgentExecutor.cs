using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Playwright;

namespace Scribe.Server.Services;

// ── Training prompt schema ───────────────────────────────────────────────────

/// <summary>
/// Structured training data stored in AppAction.TrainingPrompt (JSON).
/// Defines the Playwright steps the agent will execute for a given action.
/// </summary>
public class PlaywrightActionConfig
{
    /// <summary>Optional base URL override. If empty, uses ErpBaseUrl from settings.</summary>
    [JsonPropertyName("baseUrl")]
    public string? BaseUrl { get; set; }

    [JsonPropertyName("steps")]
    public List<PlaywrightStep> Steps { get; set; } = new();
}

public class PlaywrightStep
{
    /// <summary>
    /// Type of step:
    ///   navigate   – go to a URL
    ///   fill       – type into an input (field: key from InputData, or value: static)
    ///   select     – pick option in select element
    ///   click      – click a button/link
    ///   expect     – assert element exists (absence → block)
    ///   wait       – pause for N ms
    ///   clear      – clear an input field
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    /// <summary>URL for 'navigate' (relative or absolute).</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>CSS selector for 'fill', 'select', 'click', 'expect', 'clear'.</summary>
    [JsonPropertyName("selector")]
    public string? Selector { get; set; }

    /// <summary>Key in the operation step's InputData JSON whose value will be used.</summary>
    [JsonPropertyName("field")]
    public string? Field { get; set; }

    /// <summary>Static value to use (used when 'field' is not specified).</summary>
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    /// <summary>Human-readable description shown in logs and block reports.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>Milliseconds to wait (for 'wait' step or added delay after any step).</summary>
    [JsonPropertyName("waitMs")]
    public int WaitMs { get; set; } = 0;

    /// <summary>If true, missing element does not trigger a block (step is skipped).</summary>
    [JsonPropertyName("optional")]
    public bool Optional { get; set; } = false;
}

// ── Result types ─────────────────────────────────────────────────────────────

public enum PlaywrightStepResult { Ok, Blocked, Failed }

public record PlaywrightExecutionResult(
    PlaywrightStepResult Result,
    string Message,
    string? PageContext = null);

// ── Executor service ─────────────────────────────────────────────────────────

/// <summary>
/// Manages one Playwright browser per agent.
/// Each operation gets an isolated browser context (separate cookies/session).
/// The browser window is visible (headed) so presenters can see the agent working.
/// </summary>
public class PlaywrightExecutorService : IAsyncDisposable
{
    private IPlaywright? _playwright;
    private readonly Dictionary<int, IBrowserContext> _contexts = new();
    private IBrowser? _browser;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private readonly ILogger<PlaywrightExecutorService> _logger;

    public PlaywrightExecutorService(ILogger<PlaywrightExecutorService> logger)
    {
        _logger = logger;
    }

    // ── Public API ──────────────────────────────────────────────────────────

    /// <summary>Execute a single Playwright step for the given agent operation context.</summary>
    public async Task<PlaywrightExecutionResult> ExecuteStepAsync(
        int agentId,
        int operationId,
        string actionName,
        string trainingPromptJson,
        string inputDataJson,
        int stepIndex,
        CancellationToken ct = default)
    {
        PlaywrightActionConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<PlaywrightActionConfig>(trainingPromptJson);
        }
        catch (Exception ex)
        {
            return new(PlaywrightStepResult.Failed,
                $"Errore parsing TrainingPrompt per '{actionName}': {ex.Message}");
        }

        if (config is null || config.Steps.Count == 0)
            return new(PlaywrightStepResult.Failed, $"Nessuno step trovato nel training di '{actionName}'");

        Dictionary<string, string>? inputData;
        try
        {
            inputData = JsonSerializer.Deserialize<Dictionary<string, string>>(inputDataJson)
                        ?? new Dictionary<string, string>();
        }
        catch
        {
            inputData = new Dictionary<string, string>();
        }

        var context = await GetOrCreateContextAsync(agentId, operationId, ct);
        var page    = await GetOrCreatePageAsync(context);

        string? currentUrl = null;
        try
        {
            currentUrl = page.Url;
        }
        catch { /* ignore */ }

        foreach (var step in config.Steps)
        {
            if (ct.IsCancellationRequested) break;

            var result = await ExecuteSingleStepAsync(page, step, inputData, config.BaseUrl, ct);

            if (result != PlaywrightStepResult.Ok)
            {
                return new(result,
                    $"Mismatch in '{actionName}', step '{step.Description ?? step.Type}': elemento '{step.Selector}' non trovato o comportamento inatteso",
                    pageContext: currentUrl ?? "n/d");
            }

            // Human-pace delay so the demo looks natural on screen
            if (step.WaitMs > 0)
                await Task.Delay(step.WaitMs, ct);
            else
                await Task.Delay(400, ct); // 400ms between steps by default
        }

        return new(PlaywrightStepResult.Ok, $"'{actionName}' eseguito con successo");
    }

    /// <summary>Close and remove the browser context for the given operation when it finishes.</summary>
    public async Task CloseOperationContextAsync(int agentId, int operationId)
    {
        var key = ContextKey(agentId, operationId);
        if (_contexts.TryGetValue(key, out var ctx))
        {
            try { await ctx.CloseAsync(); } catch { /* ignore */ }
            _contexts.Remove(key);
        }
    }

    // ── Private helpers ─────────────────────────────────────────────────────

    private static int ContextKey(int agentId, int operationId) =>
        agentId * 100_000 + operationId;

    private async Task<IBrowserContext> GetOrCreateContextAsync(
        int agentId, int operationId, CancellationToken ct)
    {
        var key = ContextKey(agentId, operationId);
        if (_contexts.TryGetValue(key, out var existing)) return existing;

        var browser  = await GetBrowserAsync(ct);
        var context  = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 }
        });

        _contexts[key] = context;
        return context;
    }

    private async Task<IPage> GetOrCreatePageAsync(IBrowserContext context)
    {
        var pages = context.Pages;
        if (pages.Count > 0) return pages[0];
        return await context.NewPageAsync();
    }

    private async Task<IBrowser> GetBrowserAsync(CancellationToken ct)
    {
        if (_browser is not null) return _browser;

        await _initLock.WaitAsync(ct);
        try
        {
            if (_browser is not null) return _browser;

            _playwright = await Playwright.CreateAsync();

            // Headed mode = visible browser window (great for demos!)
            _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless  = false,
                SlowMo    = 60, // adds 60ms between Playwright actions → human-like pace
                Args      = new[] { "--start-maximized" }
            });

            _logger.LogInformation("Playwright Chromium browser launched (headed mode)");
        }
        finally
        {
            _initLock.Release();
        }
        return _browser;
    }

    private async Task<PlaywrightStepResult> ExecuteSingleStepAsync(
        IPage page,
        PlaywrightStep step,
        Dictionary<string, string> inputData,
        string? baseUrl,
        CancellationToken ct)
    {
        try
        {
            switch (step.Type.ToLowerInvariant())
            {
                case "navigate":
                {
                    var url = ResolveUrl(step.Url ?? "/", baseUrl);
                    await page.GotoAsync(url, new PageGotoOptions
                    {
                        WaitUntil = WaitUntilState.DOMContentLoaded,
                        Timeout   = 10_000
                    });
                    break;
                }

                case "fill":
                {
                    if (string.IsNullOrWhiteSpace(step.Selector))
                        return PlaywrightStepResult.Failed;

                    var value = ResolveValue(step, inputData);
                    var loc   = page.Locator(step.Selector);

                    if (!await loc.IsVisibleAsync(new LocatorIsVisibleOptions { Timeout = 5_000 }))
                    {
                        if (step.Optional) return PlaywrightStepResult.Ok;
                        return PlaywrightStepResult.Blocked; // element expected but missing
                    }

                    await loc.ClearAsync();
                    await loc.TypeAsync(value, new LocatorTypeOptions { Delay = 60 }); // simulate human typing
                    break;
                }

                case "select":
                {
                    if (string.IsNullOrWhiteSpace(step.Selector))
                        return PlaywrightStepResult.Failed;

                    var value = ResolveValue(step, inputData);
                    var loc   = page.Locator(step.Selector);

                    if (!await loc.IsVisibleAsync(new LocatorIsVisibleOptions { Timeout = 5_000 }))
                    {
                        if (step.Optional) return PlaywrightStepResult.Ok;
                        return PlaywrightStepResult.Blocked;
                    }

                    await loc.SelectOptionAsync(value);
                    break;
                }

                case "click":
                {
                    if (string.IsNullOrWhiteSpace(step.Selector))
                        return PlaywrightStepResult.Failed;

                    var loc = page.Locator(step.Selector);
                    if (!await loc.IsVisibleAsync(new LocatorIsVisibleOptions { Timeout = 5_000 }))
                    {
                        if (step.Optional) return PlaywrightStepResult.Ok;
                        return PlaywrightStepResult.Blocked;
                    }
                    await loc.ClickAsync();
                    break;
                }

                case "expect":
                {
                    if (string.IsNullOrWhiteSpace(step.Selector))
                        return PlaywrightStepResult.Ok;

                    var loc     = page.Locator(step.Selector);
                    bool exists = await loc.IsVisibleAsync(new LocatorIsVisibleOptions { Timeout = 6_000 });

                    if (!exists)
                    {
                        if (step.Optional) return PlaywrightStepResult.Ok;
                        _logger.LogWarning("BLOCK: expected element '{Sel}' not visible on {Url}",
                            step.Selector, page.Url);
                        return PlaywrightStepResult.Blocked;
                    }
                    break;
                }

                case "wait":
                    await Task.Delay(Math.Max(step.WaitMs, 200), ct);
                    break;

                case "clear":
                {
                    if (!string.IsNullOrWhiteSpace(step.Selector))
                        await page.Locator(step.Selector).ClearAsync();
                    break;
                }

                default:
                    _logger.LogWarning("Unknown Playwright step type: {Type}", step.Type);
                    break;
            }

            return PlaywrightStepResult.Ok;
        }
        catch (TimeoutException)
        {
            _logger.LogWarning("Timeout waiting for '{Sel}' in step type '{Type}'",
                step.Selector, step.Type);
            return step.Optional ? PlaywrightStepResult.Ok : PlaywrightStepResult.Blocked;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing Playwright step type '{Type}' on '{Sel}'",
                step.Type, step.Selector);
            return PlaywrightStepResult.Failed;
        }
    }

    private static string ResolveUrl(string url, string? baseUrl)
    {
        if (url.StartsWith("http://") || url.StartsWith("https://"))
            return url;
        baseUrl = (baseUrl ?? "http://localhost:5050").TrimEnd('/');
        return baseUrl + (url.StartsWith("/") ? url : "/" + url);
    }

    private static string ResolveValue(PlaywrightStep step, Dictionary<string, string> inputData)
    {
        if (!string.IsNullOrWhiteSpace(step.Field) &&
            inputData.TryGetValue(step.Field, out var v))
            return v;
        return step.Value ?? string.Empty;
    }

    // ── Dispose ─────────────────────────────────────────────────────────────

    public async ValueTask DisposeAsync()
    {
        foreach (var ctx in _contexts.Values)
            try { await ctx.CloseAsync(); } catch { /* ignore */ }

        if (_browser is not null)
            try { await _browser.CloseAsync(); } catch { /* ignore */ }

        _playwright?.Dispose();
    }
}
