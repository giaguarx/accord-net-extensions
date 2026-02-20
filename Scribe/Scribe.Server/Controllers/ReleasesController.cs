using Microsoft.AspNetCore.Mvc;
using Scribe.Server.Services;
using Scribe.Shared.DTOs;

namespace Scribe.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReleasesController : ControllerBase
{
    private readonly IReleaseService _releases;

    public ReleasesController(IReleaseService releases) => _releases = releases;

    /// <summary>Returns all releases ordered by training date descending.</summary>
    [HttpGet]
    public async Task<ActionResult<List<AppReleaseDto>>> GetAll(CancellationToken ct) =>
        Ok(await _releases.GetAllReleasesAsync(ct));

    /// <summary>Returns a single release with all its actions.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppReleaseDto>> Get(int id, CancellationToken ct)
    {
        var release = await _releases.GetReleaseAsync(id, ct);
        return release is null ? NotFound() : Ok(release);
    }

    /// <summary>
    /// Register a new release (Major / Minor / Custom).
    /// Only accessible by configuring the server — no UI form is provided.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<AppReleaseDto>> Create(
        [FromBody] CreateReleaseRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return BadRequest("Release code is required");

        var release = await _releases.CreateReleaseAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = release.Id }, release);
    }

    /// <summary>Returns all currently active actions (considering release priority).</summary>
    [HttpGet("actions/active")]
    public async Task<ActionResult<List<AppActionDto>>> GetActiveActions(CancellationToken ct) =>
        Ok(await _releases.GetActiveActionsAsync(ct));

    /// <summary>Add a new action to an existing release.</summary>
    [HttpPost("actions")]
    public async Task<ActionResult<AppActionDto>> CreateAction(
        [FromBody] CreateActionRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Action name is required");

        try
        {
            var action = await _releases.CreateActionAsync(request, ct);
            return Ok(action);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
