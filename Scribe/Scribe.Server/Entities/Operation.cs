using Scribe.Shared.Models;

namespace Scribe.Server.Entities;

public class Operation
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int AgentId { get; set; }
    public Agent Agent { get; set; } = null!;
    public OperationStatus Status { get; set; } = OperationStatus.Scheduled;
    public DateTime? ScheduledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OperationStep> Steps { get; set; } = new List<OperationStep>();
}
