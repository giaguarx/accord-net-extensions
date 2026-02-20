using Scribe.Shared.Models;

namespace Scribe.Shared.DTOs;

public class AppReleaseDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public ReleaseType Type { get; set; }
    public string TypeLabel => Type switch
    {
        ReleaseType.Major  => "Major Release",
        ReleaseType.Minor  => "Minor Release",
        ReleaseType.Custom => "Custom Release",
        _                  => "Sconosciuto"
    };
    public string Description { get; set; } = string.Empty;
    public string? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public DateTime TrainingDate { get; set; }
    public bool IsActive { get; set; }
    public int ActionCount { get; set; }
    public List<AppActionDto> Actions { get; set; } = new();
}

public class AppActionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int ReleaseId { get; set; }
    public string ReleaseCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? ActionKey { get; set; }
    public string? TrainingPrompt { get; set; }
}

public class CreateReleaseRequest
{
    public string Code { get; set; } = string.Empty;
    public ReleaseType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public DateTime TrainingDate { get; set; } = DateTime.UtcNow;
}

public class CreateActionRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int ReleaseId { get; set; }
    public string? ActionKey { get; set; }
    public string? TrainingPrompt { get; set; }
}
