using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Scribe.Server.Data;
using Scribe.Server.Entities;
using Scribe.Shared.DTOs;

namespace Scribe.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SettingsController : ControllerBase
{
    private readonly ScribeDbContext _db;

    public SettingsController(ScribeDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<AppSettingsDto>> Get(CancellationToken ct)
    {
        var s = await _db.Settings.FirstOrDefaultAsync(ct) ?? new AppSettings();
        return Ok(new AppSettingsDto
        {
            PoolSize       = s.PoolSize,
            SmtpHost       = s.SmtpHost,
            SmtpPort       = s.SmtpPort,
            SmtpUsername   = s.SmtpUsername,
            AlertEmailTo   = s.AlertEmailTo,
            AlertEmailFrom = s.AlertEmailFrom,
            OpenAiModel    = s.OpenAiModel
        });
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] AppSettingsDto dto, CancellationToken ct)
    {
        var s = await _db.Settings.FirstOrDefaultAsync(ct);
        if (s is null)
        {
            s = new AppSettings { Id = 1 };
            _db.Settings.Add(s);
        }

        s.SmtpHost       = dto.SmtpHost;
        s.SmtpPort       = dto.SmtpPort;
        s.SmtpUsername   = dto.SmtpUsername;
        s.AlertEmailTo   = dto.AlertEmailTo;
        s.AlertEmailFrom = dto.AlertEmailFrom;
        s.OpenAiModel    = dto.OpenAiModel;
        // PoolSize is managed via PUT /api/agents/pool-size

        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    /// <summary>
    /// Update only the sensitive keys (API key, SMTP password).
    /// These are never returned in the GET to avoid leaking secrets.
    /// </summary>
    [HttpPut("secrets")]
    public async Task<IActionResult> UpdateSecrets(
        [FromBody] UpdateSecretsRequest request, CancellationToken ct)
    {
        var s = await _db.Settings.FirstOrDefaultAsync(ct) ?? new AppSettings { Id = 1 };

        if (!string.IsNullOrWhiteSpace(request.SmtpPassword))
            s.SmtpPassword = request.SmtpPassword;
        if (!string.IsNullOrWhiteSpace(request.OpenAiApiKey))
            s.OpenAiApiKey = request.OpenAiApiKey;

        _db.Settings.Update(s);
        await _db.SaveChangesAsync(ct);
        return Ok();
    }
}

public class UpdateSecretsRequest
{
    public string? SmtpPassword { get; set; }
    public string? OpenAiApiKey { get; set; }
}
