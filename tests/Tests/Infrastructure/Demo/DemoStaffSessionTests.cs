using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Infrastructure.Demo;
using Infrastructure.Identity;
using Tests.Infrastructure.Identity;
using NUnit.Framework;

namespace Tests.Infrastructure.Demo;

[TestFixture]
public sealed class DemoStaffSessionTests
{
    [Test]
    public async Task StartForDemoTeacher_WhenCalled_SessionPointsToActiveDemoTeacher()
    {
        // Arrange

        var sessions = IdentityTestFiles.Sessions();
        var accounts = IdentityTestFiles.Accounts();


        // Act
        var token = DemoSession.StartForDemoTeacher(sessions, accounts);

        // Assert
        var sessionUser = await sessions.FindUserIdAsync(token);
        var isActive = await accounts.IsActiveAsync(DemoData.DemoTeacherId);
        Assert.Multiple(() =>
        {
            Assert.That(token, Has.Length.EqualTo(64));
            Assert.That(sessionUser.Value, Is.EqualTo(DemoData.DemoTeacherId));
            Assert.That(isActive, Is.True);
        });
    }

    [Test]
    public async Task StartForDemoAssistant_WhenCalled_SessionPointsToActiveDemoAssistant()
    {
        // Arrange
        var sessions = IdentityTestFiles.Sessions();
        var accounts = IdentityTestFiles.Accounts();

        // Act
        var token = DemoSession.StartForDemoAssistant(sessions, accounts);

        // Assert
        var sessionUser = await sessions.FindUserIdAsync(token);
        var isActive = await accounts.IsActiveAsync(DemoData.DemoAssistantId);
        Assert.Multiple(() =>
        {
            Assert.That(token, Has.Length.EqualTo(64));
            Assert.That(sessionUser.Value, Is.EqualTo(DemoData.DemoAssistantId));
            Assert.That(isActive, Is.True);
        });
    }


    [Test]
    public void StartForEachDemoUser_WhenCalled_ReturnsDifferentTokens()
    {
        // Arrange
        var sessions = IdentityTestFiles.Sessions();
        var accounts = IdentityTestFiles.Accounts();

        // Act
        var student = DemoSession.StartForDemoStudent(sessions, accounts);
        var teacher = DemoSession.StartForDemoTeacher(sessions, accounts);
        var assistant = DemoSession.StartForDemoAssistant(sessions, accounts);

        // Assert
        Assert.That(new[] { student, teacher, assistant }, Is.Unique);
    }

}


