using Scribe.Shared.Models;

namespace Scribe.Shared.DTOs;

public class OperationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int AgentId { get; set; }
    public string AgentCode { get; set; } = string.Empty;
    public OperationStatus Status { get; set; }
    public string StatusLabel => Status switch
    {
        OperationStatus.Scheduled => "Pianificata",
        OperationStatus.Running   => "In Esecuzione",
        OperationStatus.Completed => "Completata",
        OperationStatus.Failed    => "Fallita",
        OperationStatus.Stopped   => "Interrotta",
        _                         => "Sconosciuto"
    };
    public DateTime? ScheduledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<OperationStepDto> Steps { get; set; } = new();
    public int TotalSteps { get; set; }
    public int CompletedSteps { get; set; }
    public int BlockedSteps { get; set; }
}

public class OperationStepDto
{
    public int Id { get; set; }
    public int OperationId { get; set; }
    public int AppActionId { get; set; }
    public string AppActionName { get; set; } = string.Empty;
    public string AppActionKey { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public string InputData { get; set; } = "{}";
    public string? ExpectedResult { get; set; }
    public StepStatus Status { get; set; }
    public string StatusLabel => Status switch
    {
        StepStatus.Pending   => "In Attesa",
        StepStatus.Running   => "In Esecuzione",
        StepStatus.Completed => "Completato",
        StepStatus.Blocked   => "Bloccato",
        StepStatus.Failed    => "Fallito",
        StepStatus.Skipped   => "Saltato",
        _                    => "Sconosciuto"
    };
    public string? Result { get; set; }
    public string? BlockCode { get; set; }
    public DateTime? ExecutedAt { get; set; }
}

public class CreateOperationRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int AgentId { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public List<CreateOperationStepRequest> Steps { get; set; } = new();
}

public class CreateOperationStepRequest
{
    public int AppActionId { get; set; }
    public int OrderIndex { get; set; }
    public string InputData { get; set; } = "{}";
    public string? ExpectedResult { get; set; }
}

public class OperationFilterRequest
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public OperationStatus? Status { get; set; }
}
