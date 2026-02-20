using Scribe.Shared.Models;

namespace Scribe.Server.Entities;

public class Agent
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty; // 4-digit zero-padded e.g. "0001"
    public AgentStatus Status { get; set; } = AgentStatus.Available;
    public int? CurrentOperationId { get; set; }
    public Operation? CurrentOperation { get; set; }
    public int ConsecutiveBlocks { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();
    public ICollection<AgentBlock> Blocks { get; set; } = new List<AgentBlock>();
    public ICollection<AgentLog> Logs { get; set; } = new List<AgentLog>();
}
