using Application.Access;
using Infrastructure.Access;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// US-16: pretraga zna ulogu korisnika; nepoznat korisnik je student.
/// </summary>
[TestFixture]
public sealed class InMemoryUserRoleReaderTests
{
    private static readonly Guid Teacher = Guid.NewGuid();
    private static readonly Guid Assistant = Guid.NewGuid();

    [Test]
    public async Task KnownUsers_GetTheirRole()
    {
        var reader = new InMemoryUserRoleReader(new[] { (Teacher, UserRole.Teacher), (Assistant, UserRole.Assistant) });

        var teacher = await reader.GetRoleAsync(Teacher);
        var assistant = await reader.GetRoleAsync(Assistant);

        Assert.Multiple(() =>
        {
            Assert.That(teacher, Is.EqualTo(UserRole.Teacher));
            Assert.That(assistant, Is.EqualTo(UserRole.Assistant));
        });
    }

    [Test]
    public async Task UnknownUser_IsStudent()
    {
        var reader = new InMemoryUserRoleReader(new[] { (Teacher, UserRole.Teacher) });

        Assert.That(await reader.GetRoleAsync(Guid.NewGuid()), Is.EqualTo(UserRole.Student));
    }

    [Test]
    public async Task WithoutData_EveryoneIsStudent()
    {
        var reader = new InMemoryUserRoleReader(null);

        Assert.That(await reader.GetRoleAsync(Teacher), Is.EqualTo(UserRole.Student));
    }

    [Test]
    public async Task InvalidRecords_AreSkipped()
    {
        var reader = new InMemoryUserRoleReader(new[] { (Guid.Empty, UserRole.Teacher), (Teacher, (UserRole)99) });

        var empty = await reader.GetRoleAsync(Guid.Empty);
        var unknownRole = await reader.GetRoleAsync(Teacher);

        Assert.Multiple(() =>
        {
            Assert.That(empty, Is.EqualTo(UserRole.Student));
            Assert.That(unknownRole, Is.EqualTo(UserRole.Student));
        });
    }
}
