using Application.Access;

namespace Tests.Academic;

internal static class TestUsers
{
    public static readonly UserContext Admin = new(Guid.NewGuid(), UserRole.Administrator);
}
