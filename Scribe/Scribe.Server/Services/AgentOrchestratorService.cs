using Microsoft.EntityFrameworkCore;
using Scribe.Server.Data;
using Scribe.Server.Entities;
using Scribe.Shared.Models;

namespace Scribe.Server.Services;

/// <summary>
/// Background service that polls for scheduled operations and drives agent execution
/// via Playwright browser automation on the local machine.
/// </summary>
public class AgentOrchestratorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly PlaywrightExecutorService _playwright;
    private readonly ILogger<AgentOrchestratorService> _logger;
    private const int PollIntervalMs = 5_000;

    public AgentOrchestratorService(
        IServiceScopeFactory scopeFactory,
        PlaywrightExecutorService playwright,
        ILogger<AgentOrchestratorService> logger)
    {
        _scopeFactory = scopeFactory;
        _playwright   = playwright;
        _logger       = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AgentOrchestratorService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchScheduledOperationsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error in orchestrator loop");
            }

            await Task.Delay(PollIntervalMs, stoppingToken);
        }
    }

    private async Task DispatchScheduledOperationsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db    = scope.ServiceProvider.GetRequiredService<ScribeDbContext>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var now = DateTime.UtcNow;

        var ready = await db.Operations
            .Include(o => o.Agent)
            .Include(o => o.Steps).ThenInclude(s => s.AppAction)
            .Where(o =>
                o.Status == OperationStatus.Scheduled &&
                (o.ScheduledAt == null || o.ScheduledAt <= now) &&
                o.Agent.Status == AgentStatus.Available)
            .ToListAsync(ct);

        foreach (var op in ready)
        {
            // Run each operation on its own Task so multiple agents can execute in parallel
            _ = Task.Run(() => RunOperationAsync(op.Id, ct), ct);
        }
    }

    private async Task RunOperationAsync(int operationId, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db    = scope.ServiceProvider.GetRequiredService<ScribeDbContext>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var op = await db.Operations
            .Include(o => o.Agent)
            .Include(o => o.Steps).ThenInclude(s => s.AppAction)
            .FirstOrDefaultAsync(o => o.Id == operationId, ct);

        if (op is null) return;

        _logger.LogInformation("Starting operation '{Name}' on agent {Code}", op.Name, op.Agent.Code);

        op.Status                   = OperationStatus.Running;
        op.StartedAt                = DateTime.UtcNow;
        op.Agent.Status             = AgentStatus.Active;
        op.Agent.CurrentOperationId = op.Id;
        op.Agent.UpdatedAt          = DateTime.UtcNow;

        db.AgentLogs.Add(new AgentLog
        {
            AgentId     = op.AgentId,
            OperationId = op.Id,
            Message     = $"Avvio operazione '{op.Name}'",
            Level       = LogLevel.Info
        });

        await db.SaveChangesAsync(ct);

        bool previousWasBlock = false;

        foreach (var step in op.Steps.OrderBy(s => s.OrderIndex))
        {
            if (ct.IsCancellationRequested) break;

            // Reload in case of external stop
            await db.Entry(op).ReloadAsync(ct);
            if (op.Status == OperationStatus.Stopped) break;

            step.Status     = StepStatus.Running;
            step.ExecutedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);

            var result = await ExecuteStepWithPlaywrightAsync(op, step, ct);

            if (result.IsBlocked)
            {
                await HandleBlockAsync(db, email, op, step, result, previousWasBlock, ct);
                previousWasBlock = true;

                // If two consecutive blocks → agent is now in Error, stop the operation
                await db.Entry(op.Agent).ReloadAsync(ct);
                if (op.Agent.Status == AgentStatus.Error) break;
            }
            else
            {
                step.Status = result.Success ? StepStatus.Completed : StepStatus.Failed;
                step.Result = result.Message;
                op.Agent.ConsecutiveBlocks = 0;

                db.AgentLogs.Add(new AgentLog
                {
                    AgentId     = op.AgentId,
                    OperationId = op.Id,
                    Message     = $"Step '{step.AppAction.Name}': {(result.Success ? "OK" : "FAIL")} – {result.Message}",
                    Level       = result.Success ? LogLevel.Info : LogLevel.Warning
                });

                previousWasBlock = false;
                await db.SaveChangesAsync(ct);
            }
        }

        // Close Playwright context for this operation
        await _playwright.CloseOperationContextAsync(op.AgentId, op.Id);

        // Finalise operation
        await db.Entry(op).ReloadAsync(ct);
        if (op.Status == OperationStatus.Running)
        {
            bool anyFail   = op.Steps.Any(s => s.Status == StepStatus.Failed);
            op.Status      = anyFail ? OperationStatus.Failed : OperationStatus.Completed;
            op.CompletedAt = DateTime.UtcNow;

            op.Agent.Status             = AgentStatus.Available;
            op.Agent.CurrentOperationId = null;
            op.Agent.UpdatedAt          = DateTime.UtcNow;

            db.AgentLogs.Add(new AgentLog
            {
                AgentId     = op.AgentId,
                OperationId = op.Id,
                Message     = $"Operazione '{op.Name}' terminata: {op.Status}",
                Level       = op.Status == OperationStatus.Completed ? LogLevel.Info : LogLevel.Warning
            });

            await db.SaveChangesAsync(ct);
        }

        _logger.LogInformation("Operation '{Name}' finished with status {Status}", op.Name, op.Status);
    }

    private async Task<StepExecutionResult> ExecuteStepWithPlaywrightAsync(
        Operation op, OperationStep step, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(step.AppAction.TrainingPrompt))
        {
            _logger.LogWarning("No TrainingPrompt for action '{Action}' – skipping Playwright execution",
                step.AppAction.Name);
            return new StepExecutionResult
            {
                Success   = true,
                IsBlocked = false,
                Message   = $"Nessun training configurato per '{step.AppAction.Name}' – step saltato"
            };
        }

        var result = await _playwright.ExecuteStepAsync(
            agentId:          op.AgentId,
            operationId:      op.Id,
            actionName:       step.AppAction.Name,
            trainingPromptJson: step.AppAction.TrainingPrompt,
            inputDataJson:    step.InputData,
            stepIndex:        step.OrderIndex,
            ct:               ct);

        return new StepExecutionResult
        {
            Success     = result.Result == PlaywrightStepResult.Ok,
            IsBlocked   = result.Result == PlaywrightStepResult.Blocked,
            Message     = result.Message,
            PageContext  = result.PageContext
        };
    }

    private async Task HandleBlockAsync(
        ScribeDbContext db, IEmailService email,
        Operation op, OperationStep step, StepExecutionResult result,
        bool previousWasBlock, CancellationToken ct)
    {
        await db.Entry(op.Agent).ReloadAsync(ct);

        var blockCount    = await db.AgentBlocks.CountAsync(b => b.AgentId == op.AgentId, ct);
        var blockCode     = $"{op.Agent.Code}-{(blockCount + 1):D3}";
        var isConsecutive = previousWasBlock;

        step.Status    = StepStatus.Blocked;
        step.BlockCode = blockCode;
        step.Result    = result.Message;

        var block = new AgentBlock
        {
            BlockCode       = blockCode,
            AgentId         = op.AgentId,
            OperationStepId = step.Id,
            Description     = result.Message ?? "Mismatch layout/logica rilevato",
            PageContext     = result.PageContext,
            InputData       = step.InputData,
            IsConsecutive   = isConsecutive,
            BlockedAt       = DateTime.UtcNow,
            MailSent        = false
        };
        db.AgentBlocks.Add(block);

        if (isConsecutive)
        {
            op.Agent.Status             = AgentStatus.Error;
            op.Agent.ConsecutiveBlocks  = 2;
            op.Agent.UpdatedAt          = DateTime.UtcNow;
            op.Status                   = OperationStatus.Failed;
            op.CompletedAt              = DateTime.UtcNow;
            op.Agent.CurrentOperationId = null;

            db.AgentLogs.Add(new AgentLog
            {
                AgentId     = op.AgentId,
                OperationId = op.Id,
                Message     = $"Agente in stato ERRORE: secondo blocco consecutivo ({blockCode})",
                Level       = LogLevel.Error,
                BlockCode   = blockCode
            });
        }
        else
        {
            op.Agent.ConsecutiveBlocks = 1;
            op.Agent.UpdatedAt         = DateTime.UtcNow;

            db.AgentLogs.Add(new AgentLog
            {
                AgentId     = op.AgentId,
                OperationId = op.Id,
                Message     = $"BLOCCO {blockCode}: {result.Message}. Avanzamento allo step successivo.",
                Level       = LogLevel.Warning,
                BlockCode   = blockCode
            });
        }

        await db.SaveChangesAsync(ct);

        // Send email alert
        try
        {
            await email.SendBlockAlertAsync(
                agentCode:      op.Agent.Code,
                blockCode:      blockCode,
                operationName:  op.Name,
                stepActionName: step.AppAction.Name,
                pageContext:    result.PageContext ?? "n/d",
                inputData:      step.InputData,
                description:    result.Message ?? "Mismatch layout/logica",
                screenshotPath: null,
                ct:             ct);

            block.MailSent = true;
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send block alert email for {BlockCode}", blockCode);
        }
    }
}
