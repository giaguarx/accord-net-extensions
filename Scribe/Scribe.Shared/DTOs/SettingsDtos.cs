namespace Scribe.Shared.DTOs;

public class AppSettingsDto
{
    public int PoolSize { get; set; }
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public string SmtpUsername { get; set; } = string.Empty;
    public string AlertEmailTo { get; set; } = string.Empty;
    public string AlertEmailFrom { get; set; } = string.Empty;
    public string OpenAiModel { get; set; } = "gpt-4o";
}
