using Application.Access;
using Application.Interfaces;
using Infrastructure.Demo;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// US-09 i US-11: aplikacija koristi prava pravila pristupa nad stvarnim demo upisima.
/// </summary>
[TestFixture]
public sealed class ContentAccessRegistrationTests
{
    private static readonly Guid DemoEnrollmentId = Guid.Parse("eeeeeeee-0000-0000-0000-000000000001");

    private WebApplicationFactory<Program> _factory = null!;
    private IContentAccessPolicy _policy = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        _policy = _factory.Services.GetRequiredService<IContentAccessPolicy>();
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    [Test]
    public async Task EnrolledDemoStudent_SeesPublishedButNotDraft()
    {
        var student = new UserContext(DemoData.DemoStudentId, UserRole.Student);

        var published = await _policy.CanViewAsync(student, DemoData.ErsId, ContentState.Published);
        var draft = await _policy.CanViewAsync(student, DemoData.ErsId, ContentState.Draft);

        Assert.Multiple(() =>
        {
            Assert.That(published, Is.True);
            Assert.That(draft, Is.False);
        });
    }

    [Test]
    public async Task DemoTeacher_SeesDraftOnlyOnOwnOffering()
    {
        var teacher = new UserContext(DemoData.ErsTeacherId, UserRole.Teacher);

        var own = await _policy.CanViewAsync(teacher, DemoData.ErsId, ContentState.Draft);
        var other = await _policy.CanViewAsync(teacher, DemoData.OibId, ContentState.Draft);

        Assert.Multiple(() =>
        {
            Assert.That(own, Is.True);
            Assert.That(other, Is.False);
        });
    }

    [Test]
    public async Task TerminatedEnrollment_LosesAccessImmediately()
    {
        var student = new UserContext(DemoData.DemoStudentId, UserRole.Student);
        var enrollments = _factory.Services.GetRequiredService<IEnrollmentRepository>();

        var enrollment = await enrollments.GetByIdAsync(DemoEnrollmentId);
        enrollment!.Terminate();
        var canView = await _policy.CanViewAsync(student, DemoData.ErsId, ContentState.Published);

        Assert.That(canView, Is.False);
    }
}
