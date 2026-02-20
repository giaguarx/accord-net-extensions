using Microsoft.AspNetCore.Mvc;
using Scribe.Server.Services;
using Scribe.Shared.DTOs;

namespace Scribe.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AgentsController : ControllerBase
{
    private readonly IAgentService _agents;

    public AgentsController(IAgentService agents) => _agents = agents;

    /// <summary>Returns the full agent pool with their current status.</summary>
    [HttpGet]
    public async Task<ActionResult<List<AgentDto>>> GetAll(CancellationToken ct) =>
        Ok(await _agents.GetAllAgentsAsync(ct));

    /// <summary>Returns a single agent by ID.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AgentDto>> Get(int id, CancellationToken ct)
    {
        var agent = await _agents.GetAgentByIdAsync(id, ct);
        return agent is null ? NotFound() : Ok(agent);
    }

    /// <summary>Resize the agent pool (add/remove agents). Cannot remove Active agents.</summary>
    [HttpPut("pool-size")]
    public async Task<ActionResult<List<AgentDto>>> SetPoolSize(
        [FromBody] PoolSizeRequest request, CancellationToken ct)
    {
        if (request.Size < 0)
            return BadRequest("Pool size must be >= 0");
        try
        {
            var result = await _agents.ResizePoolAsync(request.Size, ct);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Stop the current operation of an Active agent.</summary>
    [HttpPost("{id:int}/stop")]
    public async Task<IActionResult> Stop(int id, CancellationToken ct)
    {
        var success = await _agents.StopOperationAsync(id, ct);
        return success ? Ok() : BadRequest("Agent is not Active or does not exist");
    }

    /// <summary>List operations for a specific agent with optional date filter.</summary>
    [HttpGet("{id:int}/operations")]
    public async Task<ActionResult<List<OperationDto>>> GetOperations(
        int id,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct) =>
        Ok(await _agents.GetAgentOperationsAsync(id, from, to, ct));

    /// <summary>List log entries for a specific agent, optionally filtered by operation.</summary>
    [HttpGet("{id:int}/logs")]
    public async Task<ActionResult<List<AgentLogDto>>> GetLogs(
        int id,
        [FromQuery] int? operationId,
        CancellationToken ct) =>
        Ok(await _agents.GetAgentLogsAsync(id, operationId, ct));

    /// <summary>List all block events for a specific agent.</summary>
    [HttpGet("{id:int}/blocks")]
    public async Task<ActionResult<List<AgentBlockDto>>> GetBlocks(int id, CancellationToken ct) =>
        Ok(await _agents.GetAgentBlocksAsync(id, ct));
}
