namespace Divider.DTOs.Member;

public record PendingInviteDto
{
    public Guid MemberId { get; init; }

    public Guid GroupId { get; init; }

    public required string GroupName { get; init; }
}
