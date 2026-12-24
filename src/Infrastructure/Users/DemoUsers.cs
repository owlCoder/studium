using Domain.Users;

namespace Infrastructure.Users;

public static class DemoUsers
{
    public static readonly Guid AdminId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
    public static readonly Guid StudentId = Guid.Parse("00000000-0000-0000-0000-0000000000b1");

    private static readonly DateTimeOffset SeedActivatedAtUtc =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static IEnumerable<User> Seed()
    {
        var users = new List<User>();
        AddActivated(users, AdminId, "Demo", "Administrator", "admin", UserRole.Administrator);
        AddActivated(users, StudentId, "Demo", "Student", "student", UserRole.Student);
        return users;
    }

    private static void AddActivated(
        List<User> users, Guid id, string firstName, string lastName, string username, UserRole role)
    {
        var created = User.Create(id, firstName, lastName, username, role);

        if (!created.IsSuccess || created.Value is null)
        {
            return;
        }

        created.Value.Activate(SeedActivatedAtUtc);
        users.Add(created.Value);
    }
}
