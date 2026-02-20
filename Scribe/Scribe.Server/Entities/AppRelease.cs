using Scribe.Shared.Models;

namespace Scribe.Server.Entities;

public class AppRelease
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public ReleaseType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public DateTime TrainingDate { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<AppAction> Actions { get; set; } = new List<AppAction>();
}
