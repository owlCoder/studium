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

    private static async Task<InMemoryGroupMembershipRepository> RepositoryWithAsync(params GroupMembership[] memberships)
    {
        var repository = new InMemoryGroupMembershipRepository();

        foreach (var membership in memberships)
        {
            var added = await repository.AddAsync(membership, CancellationToken.None);
            Assert.That(added.IsSuccess, Is.True);
        }

        return repository;
    }

    [Test]
    public async Task Move_EndsOldMembership_AndAddsNewOne()
    {
        var repository = await RepositoryWithAsync(NewMembership(From, Start));

        var result = await repository.MoveAsync(From, Student, MoveDate, NewMembership(To, MoveDate), CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);

        var all = await repository.GetByStudentIdAsync(Student, CancellationToken.None);
        Assert.That(all.Count, Is.EqualTo(2));
        Assert.That(all.Single(m => m.GroupId == From).EndDate, Is.EqualTo(MoveDate));
        Assert.That(all.Single(m => m.GroupId == To).IsActive, Is.True);
    }

    [Test]
    public async Task Move_EndDateBeforeStart_ReturnsError_AndChangesNothing()
    {
        var repository = await RepositoryWithAsync(NewMembership(From, Start));

        var result = await repository.MoveAsync(
            From, Student, Start.AddDays(-1), NewMembership(To, Start.AddDays(-1)), CancellationToken.None);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error!.Code, Is.EqualTo(GroupErrors.InvalidCode));

        var all = await repository.GetByStudentIdAsync(Student, CancellationToken.None);
        Assert.That(all.Count, Is.EqualTo(1));
        Assert.That(all[0].IsActive, Is.True);
    }

    [Test]
    public async Task Move_WithoutActiveSourceMembership_ReturnsNotFound_AndAddsNothing()
    {
        var repository = await RepositoryWithAsync();

        var result = await repository.MoveAsync(
            From, Student, MoveDate, NewMembership(To, MoveDate), CancellationToken.None);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error!.Code, Is.EqualTo(GroupErrors.NotFoundCode));
        Assert.That(await repository.GetByStudentIdAsync(Student, CancellationToken.None), Is.Empty);
    }

    [Test]
    public async Task Move_WhenStudentIsAlreadyActiveInTarget_ReturnsConflict_AndKeepsSource()
    {
        var repository = await RepositoryWithAsync(NewMembership(From, Start), NewMembership(To, Start));

        var result = await repository.MoveAsync(
            From, Student, MoveDate, NewMembership(To, MoveDate), CancellationToken.None);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error!.Code, Is.EqualTo(GroupErrors.ConflictCode));

        var active = await repository.GetActiveByStudentIdAsync(Student, CancellationToken.None);
        Assert.That(active.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task Add_WhenStudentIsAlreadyActiveInGroup_ReturnsConflict()
    {
        var repository = await RepositoryWithAsync(NewMembership(From, Start));

        var result = await repository.AddAsync(NewMembership(From, MoveDate), CancellationToken.None);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error!.Code, Is.EqualTo(GroupErrors.ConflictCode));
        Assert.That((await repository.GetByStudentIdAsync(Student, CancellationToken.None)).Count, Is.EqualTo(1));
    }

    [Test]
    public async Task GetByGroup_AndGetByStudent_IncludeEndedMemberships()
    {
        var ended = NewMembership(From, Start);
        var repository = await RepositoryWithAsync(ended);
        Assert.That(ended.Remove(MoveDate).IsSuccess, Is.True);

        var added = await repository.AddAsync(NewMembership(From, MoveDate.AddDays(1)), CancellationToken.None);
        Assert.That(added.IsSuccess, Is.True);

        Assert.That((await repository.GetByGroupIdAsync(From, CancellationToken.None)).Count, Is.EqualTo(2));
        Assert.That((await repository.GetByStudentIdAsync(Student, CancellationToken.None)).Count, Is.EqualTo(2));
        Assert.That((await repository.GetActiveByStudentIdAsync(Student, CancellationToken.None)).Count, Is.EqualTo(1));
    }

    [Test]
    public void Membership_IsActiveUntilEndDateIsSet()
    {
        var membership = new GroupMembership { Id = Guid.NewGuid(), StartDate = new DateTime(2026, 1, 1) };

        Assert.That(membership.IsActive, Is.True);

        var result = membership.Remove(new DateTime(2026, 2, 1));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(membership.IsActive, Is.False);
    }

    [Test]
    public void Membership_RemoveTwice_ReturnsConflict_AndKeepsFirstEndDate()
    {
        var membership = new GroupMembership { Id = Guid.NewGuid(), StartDate = new DateTime(2026, 1, 1) };
        var firstEnd = new DateTime(2026, 2, 1);

        Assert.That(membership.Remove(firstEnd).IsSuccess, Is.True);

        var second = membership.Remove(new DateTime(2026, 3, 1));

        Assert.That(second.IsSuccess, Is.False);
        Assert.That(second.Error!.Code, Is.EqualTo(GroupErrors.ConflictCode));
        Assert.That(membership.EndDate, Is.EqualTo(firstEnd));
    }
}
