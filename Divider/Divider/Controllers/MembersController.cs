using Divider.DTOs.Member;
using Divider.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Divider.Controllers;

[ApiController]
[Route("api/members")]
[Authorize]
public class MembersController : ControllerBase
{
    private readonly IMemberService _memberService;

    public MembersController(IMemberService memberService) => _memberService = memberService;

    // GET /api/members/pending-invites
    [HttpGet("pending-invites")]
    public async Task<ActionResult<List<PendingInviteDto>>> GetPendingInvites()
    {
        return Ok(await _memberService.GetPendingInvitesAsync());
    }

    // POST /api/members/{memberId}/claim
    [HttpPost("{memberId:guid}/claim")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClaimMember(Guid memberId)
    {
        await _memberService.ClaimAsync(memberId);
        return NoContent();
    }
}
