using Divider.DTOs.Group;
using Divider.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Divider.Controllers;

[ApiController]
[Route("api/groups")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly IGroupService _groupService;

    public GroupsController(IGroupService groupService) => _groupService = groupService;

    // GET /api/groups
    [HttpGet]
    public async Task<ActionResult<List<GroupDto>>> GetGroups(CancellationToken cancellationToken)
    {
        return Ok(await _groupService.GetAllAsync(cancellationToken));
    }

    // GET /api/groups/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GroupDto>> GetGroupById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _groupService.GetByIdAsync(id, cancellationToken));
    }

    // POST /api/groups
    [HttpPost]
    [ProducesResponseType<GroupDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GroupDto>> CreateGroup(CreateGroupDto request, CancellationToken cancellationToken)
    {
        var group = await _groupService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetGroupById), new { id = group.Id }, group);
    }

    // DELETE /api/groups/{id}
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteGroup(Guid id, CancellationToken cancellationToken)
    {
        await _groupService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
