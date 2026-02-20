using System.Net.Http.Json;
using Scribe.Shared.DTOs;
using Scribe.Shared.Models;

namespace Scribe.Client.Services;

/// <summary>
/// Typed HTTP client for all Scribe API calls from the Blazor WASM frontend.
/// </summary>
public class ScribeApiClient
{
    private readonly HttpClient _http;

    public ScribeApiClient(HttpClient http) => _http = http;

    // ── Agents ───────────────────────────────────────────────────────────────

    public Task<List<AgentDto>?> GetAgentsAsync() =>
        _http.GetFromJsonAsync<List<AgentDto>>("api/agents");

    public Task<AgentDto?> GetAgentAsync(int id) =>
        _http.GetFromJsonAsync<AgentDto>($"api/agents/{id}");

    public async Task<List<AgentDto>?> SetPoolSizeAsync(int size)
    {
        var resp = await _http.PutAsJsonAsync("api/agents/pool-size", new PoolSizeRequest { Size = size });
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<List<AgentDto>>();
    }

    public async Task StopAgentAsync(int agentId)
    {
        var resp = await _http.PostAsync($"api/agents/{agentId}/stop", null);
        resp.EnsureSuccessStatusCode();
    }

    public Task<List<OperationDto>?> GetAgentOperationsAsync(int agentId, DateTime? from = null, DateTime? to = null)
    {
        var q = $"api/agents/{agentId}/operations";
        var parts = new List<string>();
        if (from.HasValue) parts.Add($"from={from.Value:o}");
        if (to.HasValue)   parts.Add($"to={to.Value:o}");
        if (parts.Count > 0) q += "?" + string.Join("&", parts);
        return _http.GetFromJsonAsync<List<OperationDto>>(q);
    }

    public Task<List<AgentLogDto>?> GetAgentLogsAsync(int agentId, int? operationId = null)
    {
        var q = $"api/agents/{agentId}/logs";
        if (operationId.HasValue) q += $"?operationId={operationId}";
        return _http.GetFromJsonAsync<List<AgentLogDto>>(q);
    }

    public Task<List<AgentBlockDto>?> GetAgentBlocksAsync(int agentId) =>
        _http.GetFromJsonAsync<List<AgentBlockDto>>($"api/agents/{agentId}/blocks");

    // ── Operations ───────────────────────────────────────────────────────────

    public Task<List<OperationDto>?> GetOperationsAsync(DateTime? from = null, DateTime? to = null, OperationStatus? status = null)
    {
        var q = "api/operations";
        var parts = new List<string>();
        if (from.HasValue)   parts.Add($"from={from.Value:o}");
        if (to.HasValue)     parts.Add($"to={to.Value:o}");
        if (status.HasValue) parts.Add($"status={(int)status.Value}");
        if (parts.Count > 0) q += "?" + string.Join("&", parts);
        return _http.GetFromJsonAsync<List<OperationDto>>(q);
    }

    public Task<OperationDto?> GetOperationAsync(int id) =>
        _http.GetFromJsonAsync<OperationDto>($"api/operations/{id}");

    public async Task<OperationDto?> CreateOperationAsync(CreateOperationRequest request)
    {
        var resp = await _http.PostAsJsonAsync("api/operations", request);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<OperationDto>();
    }

    public async Task CancelOperationAsync(int id)
    {
        var resp = await _http.DeleteAsync($"api/operations/{id}");
        resp.EnsureSuccessStatusCode();
    }

    // ── Releases ─────────────────────────────────────────────────────────────

    public Task<List<AppReleaseDto>?> GetReleasesAsync() =>
        _http.GetFromJsonAsync<List<AppReleaseDto>>("api/releases");

    public Task<AppReleaseDto?> GetReleaseAsync(int id) =>
        _http.GetFromJsonAsync<AppReleaseDto>($"api/releases/{id}");

    public Task<List<AppActionDto>?> GetActiveActionsAsync() =>
        _http.GetFromJsonAsync<List<AppActionDto>>("api/releases/actions/active");

    // ── Settings ─────────────────────────────────────────────────────────────

    public Task<AppSettingsDto?> GetSettingsAsync() =>
        _http.GetFromJsonAsync<AppSettingsDto>("api/settings");

    public async Task SaveSettingsAsync(AppSettingsDto dto)
    {
        var resp = await _http.PutAsJsonAsync("api/settings", dto);
        resp.EnsureSuccessStatusCode();
    }
}
