using Infrastructure.Identity;
using Infrastructure.Users;

namespace Tests.Infrastructure.Identity;

internal static class IdentityTestFiles
{
    public static string NewPath() =>
        Path.Combine(Path.GetTempPath(), "studium-identitet-" + Guid.NewGuid().ToString("N") + ".json");

    public static JsonSessionReader Sessions() => new(NewPath());

    public static JsonAccountStatusReader Accounts() => new(NewPath(), new InMemoryUserRepository());
}
