using Scribe.Shared.Models;

namespace Scribe.Server.Entities;

public class AgentLog
{
    public int Id { get; set; }
    public int AgentId { get; set; }
    public Agent Agent { get; set; } = null!;
    public int? OperationId { get; set; }
    public Operation? Operation { get; set; }
    public string Message { get; set; } = string.Empty;
    public LogLevel Level { get; set; } = LogLevel.Info;

    /// <summary>Block code if this log entry is related to a block event</summary>
    public string? BlockCode { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
