using Microsoft.EntityFrameworkCore;
using Scribe.Server.Data;
using Scribe.Server.Entities;
using Scribe.Shared.DTOs;
using Scribe.Shared.Models;

namespace Scribe.Server.Services;

public interface IReleaseService
{
    Task<List<AppReleaseDto>> GetAllReleasesAsync(CancellationToken ct = default);
    Task<AppReleaseDto?> GetReleaseAsync(int id, CancellationToken ct = default);
    Task<AppReleaseDto> CreateReleaseAsync(CreateReleaseRequest request, CancellationToken ct = default);
    Task<AppActionDto> CreateActionAsync(CreateActionRequest request, CancellationToken ct = default);
    Task<List<AppActionDto>> GetActiveActionsAsync(CancellationToken ct = default);
}

public class ReleaseService : IReleaseService
{
    private readonly ScribeDbContext _db;
    private readonly ILogger<ReleaseService> _logger;

    public ReleaseService(ScribeDbContext db, ILogger<ReleaseService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    public async Task<List<AppReleaseDto>> GetAllReleasesAsync(CancellationToken ct = default)
    {
        var releases = await _db.Releases
            .Include(r => r.Actions)
            .OrderByDescending(r => r.TrainingDate)
            .ToListAsync(ct);

        return releases.Select(MapToDto).ToList();
    }

    public async Task<AppReleaseDto?> GetReleaseAsync(int id, CancellationToken ct = default)
    {
        var release = await _db.Releases
            .Include(r => r.Actions)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        return release is null ? null : MapToDto(release);
    }

    public async Task<AppReleaseDto> CreateReleaseAsync(CreateReleaseRequest request, CancellationToken ct = default)
    {
        var release = new AppRelease
        {
            Code         = request.Code,
            Type         = request.Type,
            Description  = request.Description,
            CustomerId   = request.CustomerId,
            CustomerName = request.CustomerName,
            TrainingDate = request.TrainingDate,
            IsActive     = true
        };

        _db.Releases.Add(release);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Release {Code} ({Type}) created", request.Code, request.Type);
        return MapToDto(release);
    }

    public async Task<AppActionDto> CreateActionAsync(CreateActionRequest request, CancellationToken ct = default)
    {
        var release = await _db.Releases.FindAsync([request.ReleaseId], ct)
            ?? throw new InvalidOperationException($"Release {request.ReleaseId} not found");

        // Deactivate any previous action with same ActionKey (override logic)
        if (!string.IsNullOrWhiteSpace(request.ActionKey))
        {
            var previous = await _db.Actions
                .Where(a => a.ActionKey == request.ActionKey && a.IsActive)
                .ToListAsync(ct);

            // Priority: Custom > Minor > Major. New action supersedes old one.
            foreach (var prev in previous)
            {
                prev.IsActive = false;
                _logger.LogInformation("Action '{Key}' in release {Rel} superseded by new release {NewRel}",
                    request.ActionKey, prev.ReleaseId, request.ReleaseId);
            }
        }

        var action = new AppAction
        {
            Name           = request.Name,
            Description    = request.Description,
            ReleaseId      = request.ReleaseId,
            ActionKey      = request.ActionKey,
            TrainingPrompt = request.TrainingPrompt,
            IsActive       = true
        };

        _db.Actions.Add(action);
        await _db.SaveChangesAsync(ct);

        return MapActionToDto(action, release.Code);
    }

    public async Task<List<AppActionDto>> GetActiveActionsAsync(CancellationToken ct = default)
    {
        var actions = await _db.Actions
            .Include(a => a.Release)
            .Where(a => a.IsActive)
            .OrderBy(a => a.Name)
            .ToListAsync(ct);

        return actions.Select(a => MapActionToDto(a, a.Release.Code)).ToList();
    }

    // ── Mapping helpers ─────────────────────────────────────────────────────────

    private static AppReleaseDto MapToDto(AppRelease r) => new()
    {
        Id           = r.Id,
        Code         = r.Code,
        Type         = r.Type,
        Description  = r.Description,
        CustomerId   = r.CustomerId,
        CustomerName = r.CustomerName,
        TrainingDate = r.TrainingDate,
        IsActive     = r.IsActive,
        ActionCount  = r.Actions.Count,
        Actions      = r.Actions.Select(a => MapActionToDto(a, r.Code)).ToList()
    };

    private static AppActionDto MapActionToDto(AppAction a, string releaseCode) => new()
    {
        Id             = a.Id,
        Name           = a.Name,
        Description    = a.Description,
        ReleaseId      = a.ReleaseId,
        ReleaseCode    = releaseCode,
        IsActive       = a.IsActive,
        ActionKey      = a.ActionKey,
        TrainingPrompt = a.TrainingPrompt
    };
}
