using Infrastructure.Demo;
using Infrastructure.Identity;
using NUnit.Framework;

namespace Tests.Infrastructure.Demo;

[TestFixture]
public sealed class DemoSessionTests
{
    [Test]
    public async Task StartForDemoStudent_SesijaVodiNaDemoStudenta_INalogJeAktivan()
    {
        var sessions = new InMemorySessionReader();
        var accounts = new InMemoryAccountStatusReader();

        var token = DemoSession.StartForDemoStudent(sessions, accounts);
        var sessionUser = await sessions.FindUserIdAsync(token);
        var isActive = await accounts.IsActiveAsync(DemoData.DemoStudentId);

        Assert.Multiple(() =>
        {
            Assert.That(token, Has.Length.EqualTo(64));
            Assert.That(sessionUser.Value, Is.EqualTo(DemoData.DemoStudentId));
            Assert.That(isActive, Is.True);
        });
    }

    [Test]
    public void StartForDemoStudent_SvakoPokretanjeDajeNoviToken()
    {
        var sessions = new InMemorySessionReader();
        var accounts = new InMemoryAccountStatusReader();

        var first = DemoSession.StartForDemoStudent(sessions, accounts);
        var second = DemoSession.StartForDemoStudent(sessions, accounts);

        Assert.That(first, Is.Not.EqualTo(second));
    }

    [Test] // Student, nastavnik i asistentkinja dobijaju sesije istim postupkom (StartFor).
    public async Task StartForEachDemoUser_WhenCalled_SessionPointsToThatUser()
    {
        // Arrange
        var sessions = new InMemorySessionReader();
        var accounts = new InMemoryAccountStatusReader();

        // Act
        var student = await sessions.FindUserIdAsync(DemoSession.StartForDemoStudent(sessions, accounts));
        var teacher = await sessions.FindUserIdAsync(DemoSession.StartForDemoTeacher(sessions, accounts));
        var assistant = await sessions.FindUserIdAsync(DemoSession.StartForDemoAssistant(sessions, accounts));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(student.Value, Is.EqualTo(DemoData.DemoStudentId));
            Assert.That(teacher.Value, Is.EqualTo(DemoData.DemoTeacherId));
            Assert.That(assistant.Value, Is.EqualTo(DemoData.DemoAssistantId));
        });
    }
}
