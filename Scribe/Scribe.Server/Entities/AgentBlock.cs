namespace Scribe.Server.Entities;

public class AgentBlock
{
    public int Id { get; set; }

    /// <summary>Format: XXXX-NNN (agent 4-digit code + 3-digit progressive per agent)</summary>
    public string BlockCode { get; set; } = string.Empty;

    public int AgentId { get; set; }
    public Agent Agent { get; set; } = null!;

    public int? OperationStepId { get; set; }
    public OperationStep? OperationStep { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>Path to screenshot file captured at the time of the block</summary>
    public string? ScreenshotPath { get; set; }

    /// <summary>Page / form context where the mismatch occurred</summary>
    public string? PageContext { get; set; }

    /// <summary>JSON of the input data being processed when blocked</summary>
    public string? InputData { get; set; }

    /// <summary>True if this is the second consecutive block (triggers Error state)</summary>
    public bool IsConsecutive { get; set; }

    public bool MailSent { get; set; }
    public DateTime BlockedAt { get; set; } = DateTime.UtcNow;
}
