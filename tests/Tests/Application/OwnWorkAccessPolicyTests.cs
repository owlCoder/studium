using Application.ContentAudience;
using Application.Groups;
using Domain.Entities;
using Infrastructure;
using NUnit.Framework;

namespace Tests.Application;

/* Priča NT: pristup sopstvenim predajama. Scenario koristi ContentVisibilityService (LP) i MoveAsync (zajednicki deo). */

[TestFixture]
public class OwnWorkAccessPolicyTests
{
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid G1 = Guid.NewGuid();
    private static readonly Guid G2 = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 9, 1);

    [Test]
    public void Owner_CanAccessOwnWork()
    {
        Assert.That(OwnWorkAccessPolicy.CanAccess(Student, Student), Is.True);
    }

    [Test]
    public void AnotherStudent_CannotAccessWork()
    {
        Assert.That(OwnWorkAccessPolicy.CanAccess(Guid.NewGuid(), Student), Is.False);
    }

    [Test]
    public void EmptyIdentity_NeverGrantsAccess()
    {
        Assert.That(OwnWorkAccessPolicy.CanAccess(Guid.Empty, Guid.Empty), Is.False);
    }

    [Test]
    public async Task GroupMoveAndAudienceChange_DoNotTakeAwayAccessToOwnWork()
    {
        var audiences = new InMemoryAudienceStore();
        var memberships = new InMemoryGroupMembershipRepository();
        var visibility = new ContentVisibilityService(audiences, memberships);
        var content = Guid.NewGuid();

        await audiences.AddOrUpdateAsync(
            new ContentTargetAudience(content, false, new List<Guid> { G1 }), CancellationToken.None);
        await memberships.AddAsync(
            new GroupMembership { Id = Guid.NewGuid(), GroupId = G1, StudentId = Student, StartDate = Start },
            CancellationToken.None);

        // Student je u grupi G1, sadrzaj je za G1: vidi sadrzaj i ima pristup svom radu.
        Assert.That(await visibility.IsVisibleToStudentAsync(content, Student, CancellationToken.None), Is.True);
        Assert.That(OwnWorkAccessPolicy.CanAccess(Student, Student), Is.True);

        // Promena grupe (ID) + izmena publike sadrzaja (AO).
        await memberships.MoveAsync(
            G1, Student, Start.AddDays(30),
            new GroupMembership { Id = Guid.NewGuid(), GroupId = G2, StudentId = Student, StartDate = Start.AddDays(30) },
            CancellationToken.None);
        var audience = (await audiences.GetByContentIdAsync(content, CancellationToken.None))!;
        audience.Change(false, new[] { G2 });

        // Vidljivost sadrzaja se promenila, ali pristup sopstvenoj ranijoj predaji nije.
        Assert.That(await visibility.IsVisibleToStudentAsync(content, Student, CancellationToken.None), Is.True);
        audience.Change(false, new[] { G1 });
        Assert.That(await visibility.IsVisibleToStudentAsync(content, Student, CancellationToken.None), Is.False);
        Assert.That(OwnWorkAccessPolicy.CanAccess(Student, Student), Is.True);
    }
}
