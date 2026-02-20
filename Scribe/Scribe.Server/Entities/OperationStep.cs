using Scribe.Shared.Models;

namespace Scribe.Server.Entities;

public class OperationStep
{
    public int Id { get; set; }
    public int OperationId { get; set; }
    public Operation Operation { get; set; } = null!;
    public int AppActionId { get; set; }
    public AppAction AppAction { get; set; } = null!;
    public int OrderIndex { get; set; }

    /// <summary>JSON with input data for this step (e.g. form fields and values)</summary>
    public string InputData { get; set; } = "{}";

    public string? ExpectedResult { get; set; }
    public StepStatus Status { get; set; } = StepStatus.Pending;
    public string? Result { get; set; }

    /// <summary>Block code if this step caused a block (XXXX-NNN format)</summary>
    public string? BlockCode { get; set; }

    public DateTime? ExecutedAt { get; set; }
}
