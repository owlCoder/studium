using Domain.Common;
using Domain.Staff;
using NUnit.Framework;

namespace Tests.Domain.Staff;

[TestFixture]
public sealed class ResponsibleTeacherRulesTests
{
    private static readonly DateTimeOffset RemovedAt = new(2026, 10, 31, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Admin = Guid.NewGuid();

    private static TeachingAssignment Assign(Guid offeringId, Responsibility responsibility = Responsibility.ResponsibleTeacher)
        => new(Guid.NewGuid(), offeringId, Guid.NewGuid(), responsibility);

    private static TeachingAssignment Removed(TeachingAssignment assignment)
    {
        var result = new TeachingAssignmentService().Remove(assignment, Admin, RemovedAt);
        Assert.That(result.IsSuccess, Is.True, result.Error);
        return result.Value!;
    }

    private static void AssertRejected(Result result, string errorCode)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error, Is.EqualTo(errorCode));
        });
    }

    // --- Dodjela: ista osoba ne može dvaput na istom izvođenju ---

    [Test]
    public void CheckAssignment_UserAlreadyActiveOnOffering_Rejects()
    {
        var offering = Guid.NewGuid();
        var existing = Assign(offering, Responsibility.Teacher);

        var result = ResponsibleTeacherRules.CheckAssignment(new[] { existing }, offering, existing.UserId);

        AssertRejected(result, ResponsibleTeacherErrorCodes.AlreadyAssigned);
    }

    [Test]
    public void CheckAssignment_SameUserOnAnotherOffering_Allows()
    {
        var existing = Assign(Guid.NewGuid(), Responsibility.Teacher);

        var result = ResponsibleTeacherRules.CheckAssignment(new[] { existing }, Guid.NewGuid(), existing.UserId);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void CheckAssignment_PreviousAssignmentRemoved_Allows()
    {
        var offering = Guid.NewGuid();
        var old = Removed(Assign(offering, Responsibility.Teacher));

        var result = ResponsibleTeacherRules.CheckAssignment(new[] { old }, offering, old.UserId);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void CheckAssignment_AssignmentsNotGiven_RejectsWithoutException()
    {
        var result = ResponsibleTeacherRules.CheckAssignment(null, Guid.NewGuid(), Guid.NewGuid());

        AssertRejected(result, ResponsibleTeacherErrorCodes.AssignmentsRequired);
    }

    // --- Uklanjanje: aktivno izvođenje mora imati bar jednog odgovornog ---

    [Test]
    public void CheckRemoval_OnlyResponsibleOnActiveOffering_Rejects()
    {
        var offering = Guid.NewGuid();
        var responsible = Assign(offering);
        var assistant = Assign(offering, Responsibility.Assistant);

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { responsible, assistant }, responsible, true);

        AssertRejected(result, ResponsibleTeacherErrorCodes.LastResponsibleTeacher);
    }

    [Test]
    public void CheckRemoval_AnotherActiveResponsibleExists_Allows()
    {
        var offering = Guid.NewGuid();
        var first = Assign(offering);
        var second = Assign(offering);

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { first, second }, first, true);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void CheckRemoval_OtherResponsibleAlreadyRemoved_IsNotCounted()
    {
        var offering = Guid.NewGuid();
        var first = Assign(offering);
        var second = Removed(Assign(offering));

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { first, second }, first, true);

        AssertRejected(result, ResponsibleTeacherErrorCodes.LastResponsibleTeacher);
    }

    [Test]
    public void CheckRemoval_ResponsibleOnAnotherOffering_IsNotCounted()
    {
        var first = Assign(Guid.NewGuid());
        var other = Assign(Guid.NewGuid());

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { first, other }, first, true);

        AssertRejected(result, ResponsibleTeacherErrorCodes.LastResponsibleTeacher);
    }

    [Test]
    public void CheckRemoval_Assistant_AlwaysAllows()
    {
        var offering = Guid.NewGuid();
        var responsible = Assign(offering);
        var assistant = Assign(offering, Responsibility.Assistant);

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { responsible, assistant }, assistant, true);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void CheckRemoval_OfferingNotActive_AllowsRemovingOnlyResponsible()
    {
        var responsible = Assign(Guid.NewGuid());

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { responsible }, responsible, false);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void CheckRemoval_AlreadyRemovedAssignment_Rejects()
    {
        var removed = Removed(Assign(Guid.NewGuid(), Responsibility.Assistant));

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { removed }, removed, true);

        AssertRejected(result, ResponsibleTeacherErrorCodes.AssignmentNotActive);
    }

    [Test]
    public void CheckRemoval_AssignmentNotGiven_RejectsWithoutException()
    {
        var result = ResponsibleTeacherRules.CheckRemoval(Array.Empty<TeachingAssignment>(), null, true);

        AssertRejected(result, ResponsibleTeacherErrorCodes.AssignmentRequired);
    }

    [Test]
    public void CheckRemoval_AssignmentsNotGiven_RejectsWithoutException()
    {
        var responsible = Assign(Guid.NewGuid());

        var result = ResponsibleTeacherRules.CheckRemoval(null, responsible, true);

        AssertRejected(result, ResponsibleTeacherErrorCodes.AssignmentsRequired);
    }

    // --- Pravilo: odgovorni nastavnik ne može ukloniti sebe ---

    [Test]
    public void ResponsibleRemovesSelf_WhileNoOtherAssigned_Rejects()
    {
        var offering = Guid.NewGuid();
        var petar = Assign(offering); // jedini odgovorni

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { petar }, petar, true);

        AssertRejected(result, ResponsibleTeacherErrorCodes.LastResponsibleTeacher);
        Assert.That(petar.IsActive, Is.True);
    }

    [Test]
    public void ResponsibleRemovesSelf_AfterAnotherAssigned_AllowsAndKeepsRecord()
    {
        var offering = Guid.NewGuid();
        var petar = Assign(offering);
        var ana = Assign(offering); // administrator je dodijelio drugog odgovornog

        var check = ResponsibleTeacherRules.CheckRemoval(new[] { petar, ana }, petar, true);
        var removal = new TeachingAssignmentService().Remove(petar, petar.UserId, RemovedAt);

        Assert.Multiple(() =>
        {
            Assert.That(check.IsSuccess, Is.True);
            Assert.That(removal.IsSuccess, Is.True);
            Assert.That(removal.Value!.IsActive, Is.False);
            Assert.That(removal.Value!.Id, Is.EqualTo(petar.Id));
            Assert.That(removal.Value!.RemovedBy, Is.EqualTo(petar.UserId));
            Assert.That(ana.IsActive, Is.True);
        });
    }

    // --- Objašnjenje: razlikuje se ko traži uklanjanje ---

    [Test]
    public void CheckRemoval_ResponsibleRemovesSelfAsOnlyResponsible_ReturnsCannotRemoveSelf()
    {
        var petar = Assign(Guid.NewGuid());

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { petar }, petar, true, requestedBy: petar.UserId);

        AssertRejected(result, ResponsibleTeacherErrorCodes.CannotRemoveSelf);
    }

    [Test]
    public void CheckRemoval_AdminRemovesOnlyResponsible_ReturnsLastResponsibleTeacher()
    {
        var petar = Assign(Guid.NewGuid());

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { petar }, petar, true, requestedBy: Admin);

        AssertRejected(result, ResponsibleTeacherErrorCodes.LastResponsibleTeacher);
    }

    [Test]
    public void CheckRemoval_ResponsibleRemovesSelfWithAnotherResponsible_Allows()
    {
        var offering = Guid.NewGuid();
        var petar = Assign(offering);
        var ana = Assign(offering);

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { petar, ana }, petar, true, requestedBy: petar.UserId);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void CheckRemoval_RemovingSelfButAlreadyRemoved_KeepsOriginalCode()
    {
        var removed = Removed(Assign(Guid.NewGuid()));

        var result = ResponsibleTeacherRules.CheckRemoval(new[] { removed }, removed, true, requestedBy: removed.UserId);

        AssertRejected(result, ResponsibleTeacherErrorCodes.AssignmentNotActive);
    }
}
