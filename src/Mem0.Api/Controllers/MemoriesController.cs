using Mem0.Core.Interfaces;
using Mem0.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace Mem0.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MemoriesController : ControllerBase
{
    private readonly IMemoryService _memoryService;

    public MemoriesController(IMemoryService memoryService)
    {
        _memoryService = memoryService;
    }

    [HttpPost]
    public async Task<ActionResult<Memory>> Add([FromBody] AddMemoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new { error = "userId and content are required" });

        var memory = await _memoryService.AddAsync(
            request.UserId,
            request.Content,
            request.Namespace,
            request.Scope,
            request.Metadata);

        return CreatedAtAction(nameof(GetById), new { id = memory.Id }, memory);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Memory>> GetById(string id)
    {
        var memory = await _memoryService.GetByIdAsync(id);
        return memory == null ? NotFound() : Ok(memory);
    }

    [HttpGet("user/{userId}")]
    public async Task<ActionResult<IEnumerable<Memory>>> GetByUserId(
        string userId,
        [FromQuery] string? ns = null,
        [FromQuery] int limit = 50)
    {
        var memories = await _memoryService.GetByUserIdAsync(userId, ns, limit);
        return Ok(memories);
    }

    [HttpPost("search")]
    public async Task<ActionResult<IEnumerable<MemorySearchResult>>> Search([FromBody] SearchMemoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Query))
            return BadRequest(new { error = "userId and query are required" });

        var results = await _memoryService.SearchAsync(
            request.UserId,
            request.Query,
            request.Namespace,
            request.Limit);

        return Ok(results);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<Memory>> Update(string id, [FromBody] UpdateMemoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new { error = "content is required" });

        try
        {
            var memory = await _memoryService.UpdateAsync(id, request.Content);
            return Ok(memory);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        await _memoryService.DeleteAsync(id);
        return NoContent();
    }

    [HttpDelete("user/{userId}")]
    public async Task<ActionResult<object>> DeleteByUserId(string userId, [FromQuery] string? ns = null)
    {
        var count = await _memoryService.DeleteByUserIdAsync(userId, ns);
        return Ok(new { deleted = count });
    }
}

public class AddMemoryRequest
{
    public string UserId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Namespace { get; set; }
    public MemoryScope Scope { get; set; } = MemoryScope.User;
    public Dictionary<string, string>? Metadata { get; set; }
}

public class SearchMemoryRequest
{
    public string UserId { get; set; } = string.Empty;
    public string Query { get; set; } = string.Empty;
    public string? Namespace { get; set; }
    public int Limit { get; set; } = 10;
}

public class UpdateMemoryRequest
{
    public string Content { get; set; } = string.Empty;
}
