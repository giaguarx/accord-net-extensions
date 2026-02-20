using Scribe.Shared.Models;

namespace Scribe.Shared.DTOs;

public class AgentDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public AgentStatus Status { get; set; }
    public string StatusLabel => Status switch
    {
        AgentStatus.Available => "Disponibile",
        AgentStatus.Active    => "Attivo",
        AgentStatus.Blocked   => "Bloccato",
        AgentStatus.Error     => "Errore",
        _                     => "Sconosciuto"
    };
    public string? CurrentOperationName { get; set; }
    public int? CurrentOperationId { get; set; }
    public int ConsecutiveBlocks { get; set; }
    public int TotalBlocks { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PoolSizeRequest
{
    public int Size { get; set; }
}

public class AgentLogDto
{
    public int Id { get; set; }
    public int AgentId { get; set; }
    public string AgentCode { get; set; } = string.Empty;
    public int? OperationId { get; set; }
    public string? OperationName { get; set; }
    public string Message { get; set; } = string.Empty;
    public LogLevel Level { get; set; }
    public string? BlockCode { get; set; }
    public DateTime Timestamp { get; set; }
}

public class AgentBlockDto
{
    public int Id { get; set; }
    public string BlockCode { get; set; } = string.Empty;
    public int AgentId { get; set; }
    public string AgentCode { get; set; } = string.Empty;
    public int? OperationStepId { get; set; }
    public string? StepActionName { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? PageContext { get; set; }
    public string? InputData { get; set; }
    public bool IsConsecutive { get; set; }
    public bool MailSent { get; set; }
    public DateTime BlockedAt { get; set; }
}
