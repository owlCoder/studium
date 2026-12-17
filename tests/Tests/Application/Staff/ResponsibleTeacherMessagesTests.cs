using Application.Staff;
using Domain.Staff;
using NUnit.Framework;

namespace Tests.Application.Staff;

[TestFixture]
public sealed class ResponsibleTeacherMessagesTests
{
    [Test]
    public void Explain_CannotRemoveSelf_SaysWhyAndWhatToDo()
    {
        var message = ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.CannotRemoveSelf);

        Assert.Multiple(() =>
        {
            Assert.That(message, Does.Contain("Ne možete ukloniti sebe"));
            Assert.That(message, Does.Contain("jedini odgovorni nastavnik"));
            Assert.That(message, Does.Contain("Zamolite administratora"));
        });
    }

    [Test]
    public void Explain_LastResponsibleTeacher_SaysToAssignAnotherFirst()
    {
        var message = ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.LastResponsibleTeacher);

        Assert.That(message, Does.Contain("Prvo dodijelite drugog odgovornog nastavnika"));
    }

    [TestCase(ResponsibleTeacherErrorCodes.CannotRemoveSelf)]
    [TestCase(ResponsibleTeacherErrorCodes.LastResponsibleTeacher)]
    [TestCase(ResponsibleTeacherErrorCodes.AlreadyAssigned)]
    [TestCase(ResponsibleTeacherErrorCodes.AssignmentNotActive)]
    [TestCase(ResponsibleTeacherErrorCodes.AssignmentRequired)]
    [TestCase(ResponsibleTeacherErrorCodes.AssignmentsRequired)]
    [TestCase(ResponsibleTeacherErrorCodes.NotAdministrator)]
    [TestCase(ResponsibleTeacherErrorCodes.OfferingNotFound)]
    [TestCase(ResponsibleTeacherErrorCodes.OfferingClosed)]
    [TestCase(ResponsibleTeacherErrorCodes.UserNotFound)]
    [TestCase(ResponsibleTeacherErrorCodes.UserInactive)]
    [TestCase(ResponsibleTeacherErrorCodes.UserNotTeacher)]
    [TestCase(ResponsibleTeacherErrorCodes.CurrentResponsibleNotFound)]
    [TestCase(ResponsibleTeacherErrorCodes.AlreadyResponsible)]
    public void Explain_EveryRuleCode_HasOwnMessage(string errorCode)
    {
        var message = ResponsibleTeacherMessages.Explain(errorCode);

        Assert.Multiple(() =>
        {
            Assert.That(message, Is.Not.Empty);
            Assert.That(message, Is.Not.EqualTo(ResponsibleTeacherMessages.Unknown));
            Assert.That(message, Does.Not.Contain(errorCode), "korisnik ne treba da vidi tehnički kod");
        });
    }

    [TestCase("NepostojeciKod")]
    [TestCase("")]
    [TestCase(null)]
    public void Explain_UnknownCode_ReturnsGeneralMessageWithoutException(string? errorCode)
    {
        var message = ResponsibleTeacherMessages.Explain(errorCode);

        Assert.That(message, Is.EqualTo(ResponsibleTeacherMessages.Unknown));
    }
}
