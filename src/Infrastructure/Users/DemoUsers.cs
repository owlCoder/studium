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
        var admin = new User(AdminId, "Demo", "Administrator", "admin", UserRole.Administrator);
        var student = new User(StudentId, "Demo", "Student", "student", UserRole.Student);

        admin.Activate(SeedActivatedAtUtc);
        student.Activate(SeedActivatedAtUtc);

        return new[] { admin, student };
    }
}
