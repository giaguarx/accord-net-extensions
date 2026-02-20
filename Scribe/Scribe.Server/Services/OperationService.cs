using Microsoft.EntityFrameworkCore;
using Scribe.Server.Data;
using Scribe.Server.Entities;
using Scribe.Shared.DTOs;
using Scribe.Shared.Models;

namespace Scribe.Server.Services;

public interface IOperationService
{
    Task<OperationDto> CreateOperationAsync(CreateOperationRequest request, CancellationToken ct = default);
    Task<OperationDto?> GetOperationAsync(int id, CancellationToken ct = default);
    Task<List<OperationDto>> GetAllOperationsAsync(OperationFilterRequest? filter, CancellationToken ct = default);
    Task<bool> CancelOperationAsync(int id, CancellationToken ct = default);
}

public class OperationService : IOperationService
{
    private readonly ScribeDbContext _db;
    private readonly ILogger<OperationService> _logger;

    public OperationService(ScribeDbContext db, ILogger<OperationService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task<OperationDto> CreateOperationAsync(CreateOperationRequest request, CancellationToken ct = default)
    {
        var agent = await _db.Agents.FindAsync([request.AgentId], ct)
            ?? throw new InvalidOperationException($"Agent {request.AgentId} not found");

        if (agent.Status != AgentStatus.Available)
            throw new InvalidOperationException($"Agent {agent.Code} is not Available (current status: {agent.Status})");

        if (!request.Steps.Any())
            throw new InvalidOperationException("An operation must have at least one step");

        // Validate all action IDs exist
        var actionIds = request.Steps.Select(s => s.AppActionId).Distinct().ToList();
        var foundActions = await _db.Actions
            .Where(a => actionIds.Contains(a.Id) && a.IsActive)
            .ToListAsync(ct);

        if (foundActions.Count != actionIds.Count)
        {
            var missing = actionIds.Except(foundActions.Select(a => a.Id));
            throw new InvalidOperationException($"Actions not found or inactive: {string.Join(", ", missing)}");
        }

        var operation = new Operation
        {
            Name        = request.Name,
            Description = request.Description,
            AgentId     = request.AgentId,
            Status      = request.ScheduledAt.HasValue ? OperationStatus.Scheduled : OperationStatus.Scheduled,
            ScheduledAt = request.ScheduledAt,
            CreatedAt   = DateTime.UtcNow,
            Steps       = request.Steps.Select(s => new OperationStep
            {
                AppActionId    = s.AppActionId,
                OrderIndex     = s.OrderIndex,
                InputData      = s.InputData,
                ExpectedResult = s.ExpectedResult,
                Status         = StepStatus.Pending
            }).ToList()
        };

        _db.Operations.Add(operation);

        _db.AgentLogs.Add(new AgentLog
        {
            AgentId   = request.AgentId,
            Message   = $"Operazione '{request.Name}' creata con {request.Steps.Count} step",
            Level     = LogLevel.Info
        });

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Operation '{Name}' created for agent {AgentId}", request.Name, request.AgentId);

        return await GetOperationAsync(operation.Id, ct)
            ?? throw new InvalidOperationException("Failed to load created operation");
    }

    public async Task<OperationDto?> GetOperationAsync(int id, CancellationToken ct = default)
    {
        var op = await _db.Operations
            .Include(o => o.Agent)
            .Include(o => o.Steps).ThenInclude(s => s.AppAction)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        return op is null ? null : AgentService.MapOperationToDto(op);
    }

    public async Task<List<OperationDto>> GetAllOperationsAsync(OperationFilterRequest? filter, CancellationToken ct = default)
    {
        var query = _db.Operations
            .Include(o => o.Agent)
            .Include(o => o.Steps).ThenInclude(s => s.AppAction)
            .AsQueryable();

        if (filter?.FromDate.HasValue == true)
            query = query.Where(o => o.CreatedAt >= filter.FromDate.Value);
        if (filter?.ToDate.HasValue == true)
            query = query.Where(o => o.CreatedAt <= filter.ToDate.Value);
        if (filter?.Status.HasValue == true)
            query = query.Where(o => o.Status == filter.Status.Value);

        var ops = await query.OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
        return ops.Select(AgentService.MapOperationToDto).ToList();
    }

    public async Task<bool> CancelOperationAsync(int id, CancellationToken ct = default)
    {
        var op = await _db.Operations
            .Include(o => o.Agent)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (op is null) return false;
        if (op.Status is OperationStatus.Completed or OperationStatus.Stopped) return false;

        op.Status      = OperationStatus.Stopped;
        op.CompletedAt = DateTime.UtcNow;

        if (op.Agent.Status == AgentStatus.Active && op.Agent.CurrentOperationId == id)
        {
            op.Agent.Status             = AgentStatus.Available;
            op.Agent.CurrentOperationId = null;
            op.Agent.UpdatedAt          = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
        return true;
    }
}
