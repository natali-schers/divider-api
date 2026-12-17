using Divider.Services.Interfaces;

namespace Divider.Tests.Support;

public sealed class FakeCurrentUserService : ICurrentUserService
{
    public Guid UserId { get; set; }
}
