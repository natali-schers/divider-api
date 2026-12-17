using Divider.DTOs.Member;

namespace Divider.DTOs.Group;

public record GroupDto
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public List<MemberDto> Members { get; init; } = [];
}
