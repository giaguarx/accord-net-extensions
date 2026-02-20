namespace Scribe.Server.Entities;

public class AppAction
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int ReleaseId { get; set; }
    public AppRelease Release { get; set; } = null!;
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Unique logical identifier for this action (e.g. "INSERT_ORDER").
    /// Used to detect override between releases: Custom > Minor > Major.
    /// </summary>
    public string? ActionKey { get; set; }

    /// <summary>
    /// The training prompt / instructions sent to GPT-4o for executing this action.
    /// </summary>
    public string? TrainingPrompt { get; set; }

    public ICollection<OperationStep> OperationSteps { get; set; } = new List<OperationStep>();
}
