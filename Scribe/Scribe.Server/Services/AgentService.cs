using Microsoft.EntityFrameworkCore;
using Scribe.Server.Data;
using Scribe.Server.Entities;
using Scribe.Shared.DTOs;
using Scribe.Shared.Models;

namespace Scribe.Server.Services;

public interface IAgentService
{
    Task<List<AgentDto>> GetAllAgentsAsync(CancellationToken ct = default);
    Task<AgentDto?> GetAgentByIdAsync(int id, CancellationToken ct = default);
    Task<List<AgentDto>> ResizePoolAsync(int newSize, CancellationToken ct = default);
    Task<bool> StopOperationAsync(int agentId, CancellationToken ct = default);
    Task<List<OperationDto>> GetAgentOperationsAsync(int agentId, DateTime? from, DateTime? to, CancellationToken ct = default);
    Task<List<AgentLogDto>> GetAgentLogsAsync(int agentId, int? operationId, CancellationToken ct = default);
    Task<List<AgentBlockDto>> GetAgentBlocksAsync(int agentId, CancellationToken ct = default);
}

public class AgentService : IAgentService
{
    private readonly ScribeDbContext _db;
    private readonly ILogger<AgentService> _logger;

    public AgentService(ScribeDbContext db, ILogger<AgentService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task<List<AgentDto>> GetAllAgentsAsync(CancellationToken ct = default)
    {
        var agents = await _db.Agents
            .Include(a => a.CurrentOperation)
            .Include(a => a.Blocks)
            .OrderBy(a => a.Code)
            .ToListAsync(ct);

        return agents.Select(MapToDto).ToList();
    }

    public async Task<AgentDto?> GetAgentByIdAsync(int id, CancellationToken ct = default)
    {
        var agent = await _db.Agents
            .Include(a => a.CurrentOperation)
            .Include(a => a.Blocks)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        return agent is null ? null : MapToDto(agent);
    }

    public async Task<List<AgentDto>> ResizePoolAsync(int newSize, CancellationToken ct = default)
    {
        if (newSize < 0) throw new ArgumentException("Pool size cannot be negative", nameof(newSize));

        var existing = await _db.Agents.OrderBy(a => a.Code).ToListAsync(ct);
        var currentSize = existing.Count;

        if (newSize > currentSize)
        {
            // Add agents
            for (int i = currentSize + 1; i <= newSize; i++)
            {
                var code = i.ToString("D4");
                _db.Agents.Add(new Agent { Code = code, Status = AgentStatus.Available });
            }
        }
        else if (newSize < currentSize)
        {
            // Remove agents that are Available (cannot remove Active/Blocked)
            var toRemove = existing
                .OrderByDescending(a => a.Code)
                .Where(a => a.Status == AgentStatus.Available)
                .Take(currentSize - newSize)
                .ToList();

            _db.Agents.RemoveRange(toRemove);
        }

        // Update settings
        var settings = await _db.Settings.FirstOrDefaultAsync(ct) ?? new AppSettings();
        settings.PoolSize = newSize;
        _db.Settings.Update(settings);

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Agent pool resized from {Old} to {New}", currentSize, newSize);

        return await GetAllAgentsAsync(ct);
    }

    public async Task<bool> StopOperationAsync(int agentId, CancellationToken ct = default)
    {
        var agent = await _db.Agents
            .Include(a => a.CurrentOperation)
            .FirstOrDefaultAsync(a => a.Id == agentId, ct);

        if (agent is null || agent.Status != AgentStatus.Active)
            return false;

        if (agent.CurrentOperation is not null)
        {
            agent.CurrentOperation.Status      = OperationStatus.Stopped;
            agent.CurrentOperation.CompletedAt = DateTime.UtcNow;
        }

        agent.Status             = AgentStatus.Available;
        agent.CurrentOperationId = null;
        agent.UpdatedAt          = DateTime.UtcNow;

        _db.AgentLogs.Add(new AgentLog
        {
            AgentId     = agentId,
            OperationId = agent.CurrentOperation?.Id,
            Message     = "Operazione interrotta manualmente dall'operatore",
            Level       = LogLevel.Warning
        });

        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<List<OperationDto>> GetAgentOperationsAsync(
        int agentId, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = _db.Operations
            .Include(o => o.Steps).ThenInclude(s => s.AppAction)
            .Where(o => o.AgentId == agentId);

        if (from.HasValue)  query = query.Where(o => o.CreatedAt >= from.Value);
        if (to.HasValue)    query = query.Where(o => o.CreatedAt <= to.Value);

        var ops = await query.OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
        return ops.Select(MapOperationToDto).ToList();
    }

    public async Task<List<AgentLogDto>> GetAgentLogsAsync(int agentId, int? operationId, CancellationToken ct = default)
    {
        var query = _db.AgentLogs
            .Include(l => l.Agent)
            .Include(l => l.Operation)
            .Where(l => l.AgentId == agentId);

        if (operationId.HasValue)
            query = query.Where(l => l.OperationId == operationId);

        var logs = await query.OrderByDescending(l => l.Timestamp).ToListAsync(ct);

        return logs.Select(l => new AgentLogDto
        {
            Id            = l.Id,
            AgentId       = l.AgentId,
            AgentCode     = l.Agent.Code,
            OperationId   = l.OperationId,
            OperationName = l.Operation?.Name,
            Message       = l.Message,
            Level         = l.Level,
            BlockCode     = l.BlockCode,
            Timestamp     = l.Timestamp
        }).ToList();
    }

    public async Task<List<AgentBlockDto>> GetAgentBlocksAsync(int agentId, CancellationToken ct = default)
    {
        var blocks = await _db.AgentBlocks
            .Include(b => b.Agent)
            .Include(b => b.OperationStep).ThenInclude(s => s!.AppAction)
            .Where(b => b.AgentId == agentId)
            .OrderByDescending(b => b.BlockedAt)
            .ToListAsync(ct);

        return blocks.Select(b => new AgentBlockDto
        {
            Id              = b.Id,
            BlockCode       = b.BlockCode,
            AgentId         = b.AgentId,
            AgentCode       = b.Agent.Code,
            OperationStepId = b.OperationStepId,
            StepActionName  = b.OperationStep?.AppAction.Name,
            Description     = b.Description,
            PageContext     = b.PageContext,
            InputData       = b.InputData,
            IsConsecutive   = b.IsConsecutive,
            MailSent        = b.MailSent,
            BlockedAt       = b.BlockedAt
        }).ToList();
    }

    // ── Mapping helpers ─────────────────────────────────────────────────────────

    private static AgentDto MapToDto(Agent a) => new()
    {
        Id                   = a.Id,
        Code                 = a.Code,
        Status               = a.Status,
        CurrentOperationId   = a.CurrentOperationId,
        CurrentOperationName = a.CurrentOperation?.Name,
        ConsecutiveBlocks    = a.ConsecutiveBlocks,
        TotalBlocks          = a.Blocks.Count,
        CreatedAt            = a.CreatedAt,
        UpdatedAt            = a.UpdatedAt
    };

    internal static OperationDto MapOperationToDto(Operation o) => new()
    {
        Id             = o.Id,
        Name           = o.Name,
        Description    = o.Description,
        AgentId        = o.AgentId,
        AgentCode      = o.Agent?.Code ?? string.Empty,
        Status         = o.Status,
        ScheduledAt    = o.ScheduledAt,
        StartedAt      = o.StartedAt,
        CompletedAt    = o.CompletedAt,
        CreatedAt      = o.CreatedAt,
        TotalSteps     = o.Steps.Count,
        CompletedSteps = o.Steps.Count(s => s.Status == StepStatus.Completed),
        BlockedSteps   = o.Steps.Count(s => s.Status == StepStatus.Blocked),
        Steps          = o.Steps.OrderBy(s => s.OrderIndex).Select(s => new OperationStepDto
        {
            Id             = s.Id,
            OperationId    = s.OperationId,
            AppActionId    = s.AppActionId,
            AppActionName  = s.AppAction?.Name ?? string.Empty,
            AppActionKey   = s.AppAction?.ActionKey ?? string.Empty,
            OrderIndex     = s.OrderIndex,
            InputData      = s.InputData,
            ExpectedResult = s.ExpectedResult,
            Status         = s.Status,
            Result         = s.Result,
            BlockCode      = s.BlockCode,
            ExecutedAt     = s.ExecutedAt
        }).ToList()
    };
}
