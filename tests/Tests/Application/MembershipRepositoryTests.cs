using Domain.Entities;
using Infrastructure;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class MembershipRepositoryTests
{
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid From = Guid.NewGuid();
    private static readonly Guid To = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 9, 1);
    private static readonly DateTime MoveDate = new(2026, 10, 1);

    private static GroupMembership NewMembership(Guid group, DateTime start) =>
        new() { Id = Guid.NewGuid(), GroupId = group, StudentId = Student, StartDate = start };

    [Test]
    public async Task Move_EndsOldMembership_AndAddsNewOne()
    {
        var repository = new InMemoryGroupMembershipRepository();
        await repository.AddAsync(NewMembership(From, Start), CancellationToken.None);

        await repository.MoveAsync(From, Student, MoveDate, NewMembership(To, MoveDate), CancellationToken.None);

        var all = await repository.GetByStudentIdAsync(Student, CancellationToken.None);
        Assert.That(all.Count, Is.EqualTo(2));
        Assert.That(all.Single(m => m.GroupId == From).EndDate, Is.EqualTo(MoveDate));
        Assert.That(all.Single(m => m.GroupId == To).IsActive, Is.True);
    }

    [Test]
    public async Task Move_EndDateBeforeStart_Throws_AndChangesNothing()
    {
        var repository = new InMemoryGroupMembershipRepository();
        await repository.AddAsync(NewMembership(From, Start), CancellationToken.None);

        Assert.ThrowsAsync<ArgumentException>(async () => await repository.MoveAsync(
            From, Student, Start.AddDays(-1), NewMembership(To, Start.AddDays(-1)), CancellationToken.None));

        var all = await repository.GetByStudentIdAsync(Student, CancellationToken.None);
        Assert.That(all.Count, Is.EqualTo(1));
        Assert.That(all[0].IsActive, Is.True);
    }

    [Test]
    public async Task Move_WithoutActiveSourceMembership_ThrowsNotFound_AndAddsNothing()
    {
        var repository = new InMemoryGroupMembershipRepository();

        Assert.ThrowsAsync<KeyNotFoundException>(async () => await repository.MoveAsync(
            From, Student, MoveDate, NewMembership(To, MoveDate), CancellationToken.None));

        Assert.That(await repository.GetByStudentIdAsync(Student, CancellationToken.None), Is.Empty);
    }

    [Test]
    public async Task Move_WhenStudentIsAlreadyActiveInTarget_Throws_AndKeepsSource()
    {
        var repository = new InMemoryGroupMembershipRepository();
        await repository.AddAsync(NewMembership(From, Start), CancellationToken.None);
        await repository.AddAsync(NewMembership(To, Start), CancellationToken.None);

        Assert.ThrowsAsync<InvalidOperationException>(async () => await repository.MoveAsync(
            From, Student, MoveDate, NewMembership(To, MoveDate), CancellationToken.None));

        var active = await repository.GetActiveByStudentIdAsync(Student, CancellationToken.None);
        Assert.That(active.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task GetByGroup_AndGetByStudent_IncludeEndedMemberships()
    {
        var repository = new InMemoryGroupMembershipRepository();
        var ended = NewMembership(From, Start);
        await repository.AddAsync(ended, CancellationToken.None);
        ended.Remove(MoveDate);
        await repository.AddAsync(NewMembership(From, MoveDate.AddDays(1)), CancellationToken.None);

        Assert.That((await repository.GetByGroupIdAsync(From, CancellationToken.None)).Count, Is.EqualTo(2));
        Assert.That((await repository.GetByStudentIdAsync(Student, CancellationToken.None)).Count, Is.EqualTo(2));
        Assert.That((await repository.GetActiveByStudentIdAsync(Student, CancellationToken.None)).Count, Is.EqualTo(1));
    }

    [Test]
    public void Membership_IsActiveUntilEndDateIsSet()
    {
        var membership = new GroupMembership { Id = Guid.NewGuid(), StartDate = new DateTime(2026, 1, 1) };

        Assert.That(membership.IsActive, Is.True);

        membership.Remove(new DateTime(2026, 2, 1));

        Assert.That(membership.IsActive, Is.False);
    }
}