using Microsoft.AspNetCore.Mvc;
using Scribe.Server.Services;
using Scribe.Shared.DTOs;

namespace Scribe.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OperationsController : ControllerBase
{
    private readonly IOperationService _ops;

    public OperationsController(IOperationService ops) => _ops = ops;

    /// <summary>List all operations with optional filters.</summary>
    [HttpGet]
    public async Task<ActionResult<List<OperationDto>>> GetAll(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int? status,
        CancellationToken ct)
    {
        var filter = new OperationFilterRequest
        {
            FromDate = from,
            ToDate   = to,
            Status   = status.HasValue ? (Scribe.Shared.Models.OperationStatus)status.Value : null
        };
        return Ok(await _ops.GetAllOperationsAsync(filter, ct));
    }

    /// <summary>Get a single operation with all its steps and execution details.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<OperationDto>> Get(int id, CancellationToken ct)
    {
        var op = await _ops.GetOperationAsync(id, ct);
        return op is null ? NotFound() : Ok(op);
    }

    /// <summary>Create and assign a new operation to an Available agent.</summary>
    [HttpPost]
    public async Task<ActionResult<OperationDto>> Create(
        [FromBody] CreateOperationRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Operation name is required");

        try
        {
            var op = await _ops.CreateOperationAsync(request, ct);
            return CreatedAtAction(nameof(Get), new { id = op.Id }, op);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Cancel/stop a Scheduled or Running operation.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var success = await _ops.CancelOperationAsync(id, ct);
        return success ? Ok() : BadRequest("Operation cannot be cancelled (not found or already finished)");
    }
}
