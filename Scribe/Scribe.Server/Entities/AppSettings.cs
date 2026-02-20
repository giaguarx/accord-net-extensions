namespace Scribe.Server.Entities;

/// <summary>Single-row settings table (Id is always 1)</summary>
public class AppSettings
{
    public int Id { get; set; } = 1;
    public int PoolSize { get; set; } = 1;
    public string SmtpHost { get; set; } = "smtp.example.com";
    public int SmtpPort { get; set; } = 587;
    public string SmtpUsername { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
    public string AlertEmailTo { get; set; } = string.Empty;
    public string AlertEmailFrom { get; set; } = "scribe@example.com";
    public string OpenAiApiKey { get; set; } = string.Empty;
    public string OpenAiModel { get; set; } = "gpt-4o";
}
