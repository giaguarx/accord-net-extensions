using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Scribe.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Scribe.Server.Services;

public interface IEmailService
{
    Task SendBlockAlertAsync(
        string agentCode,
        string blockCode,
        string operationName,
        string stepActionName,
        string pageContext,
        string inputData,
        string description,
        string? screenshotPath,
        CancellationToken ct = default);
}

public class EmailService : IEmailService
{
    private readonly ScribeDbContext _db;
    private readonly ILogger<EmailService> _logger;

    public EmailService(ScribeDbContext db, ILogger<EmailService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task SendBlockAlertAsync(
        string agentCode,
        string blockCode,
        string operationName,
        string stepActionName,
        string pageContext,
        string inputData,
        string description,
        string? screenshotPath,
        CancellationToken ct = default)
    {
        var settings = await _db.Settings.FirstOrDefaultAsync(cancellationToken: ct);
        if (settings is null || string.IsNullOrWhiteSpace(settings.AlertEmailTo))
        {
            _logger.LogWarning("Email settings not configured – block alert not sent for {BlockCode}", blockCode);
            return;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Scribe AI Agent", settings.AlertEmailFrom));
            message.To.Add(MailboxAddress.Parse(settings.AlertEmailTo));
            message.Subject = $"[SCRIBE BLOCCO] Agente {agentCode} – {blockCode}";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = BuildHtmlBody(agentCode, blockCode, operationName, stepActionName,
                                         pageContext, inputData, description)
            };

            if (!string.IsNullOrWhiteSpace(screenshotPath) && File.Exists(screenshotPath))
                bodyBuilder.Attachments.Add(screenshotPath);

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort,
                SecureSocketOptions.StartTlsWhenAvailable, ct);

            if (!string.IsNullOrWhiteSpace(settings.SmtpUsername))
                await client.AuthenticateAsync(settings.SmtpUsername, settings.SmtpPassword, ct);

            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);

            _logger.LogInformation("Block alert email sent for {BlockCode} to {To}", blockCode, settings.AlertEmailTo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send block alert email for {BlockCode}", blockCode);
            throw;
        }
    }

    private static string BuildHtmlBody(
        string agentCode, string blockCode, string operationName,
        string stepActionName, string pageContext, string inputData, string description)
    {
        return $"""
        <!DOCTYPE html>
        <html lang="it">
        <head><meta charset="utf-8"><style>
          body {{ font-family: Arial, sans-serif; font-size: 14px; color: #333; }}
          .header {{ background:#c0392b; color:#fff; padding:16px 24px; border-radius:4px 4px 0 0; }}
          .content {{ border:1px solid #ddd; border-top:none; padding:24px; border-radius:0 0 4px 4px; }}
          table {{ border-collapse:collapse; width:100%; margin-top:12px; }}
          td, th {{ border:1px solid #ddd; padding:8px 12px; text-align:left; }}
          th {{ background:#f5f5f5; font-weight:600; width:200px; }}
          .code {{ font-family:monospace; background:#f0f0f0; padding:2px 6px; border-radius:3px; }}
          pre {{ background:#f9f9f9; border:1px solid #e0e0e0; padding:12px; border-radius:4px;
                 overflow-x:auto; font-size:12px; white-space:pre-wrap; word-break:break-all; }}
        </style></head>
        <body>
          <div class="header">
            <h2 style="margin:0;">⚠️ SCRIBE – Agente Bloccato</h2>
            <p style="margin:4px 0 0;">Codice Blocco: <strong>{blockCode}</strong></p>
          </div>
          <div class="content">
            <p>L'agente Scribe ha rilevato un <strong>mismatch di layout/logica</strong> durante l'esecuzione
               e non può continuare questa azione. Le azioni successive verranno eseguite normalmente.</p>
            <table>
              <tr><th>Codice Agente</th><td><span class="code">{agentCode}</span></td></tr>
              <tr><th>Codice Blocco</th><td><span class="code">{blockCode}</span></td></tr>
              <tr><th>Operazione</th><td>{operationName}</td></tr>
              <tr><th>Azione Bloccata</th><td>{stepActionName}</td></tr>
              <tr><th>Pagina / Contesto</th><td>{pageContext}</td></tr>
              <tr><th>Data/Ora Blocco</th><td>{DateTime.UtcNow:dd/MM/yyyy HH:mm:ss} UTC</td></tr>
            </table>
            <h3>Descrizione del Problema</h3>
            <p>{description}</p>
            <h3>Dati di Input al Momento del Blocco</h3>
            <pre>{inputData}</pre>
            <p style="color:#888;font-size:12px;margin-top:24px;">
              Questo messaggio è stato generato automaticamente da Scribe AI Agent.
            </p>
          </div>
        </body>
        </html>
        """;
    }
}
