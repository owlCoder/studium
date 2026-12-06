using System.Net;
using System.Net.Http.Json;
using Api.Authentication;
using Api.Controllers;
using Application.Assignments;
using Application.Submissions;
using Domain.Assignments;
using Domain.Submissions;
using Infrastructure.Demo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests;

/// <summary>
/// ST-012: predaja i zamena rada kroz API, sa pravim adapterima.
/// Zadatak dolazi iz ST-011 (IAssignmentRepository), a članstvo iz upisa (ST-006).
/// Demo student je aktivan član ERS izvođenja.
/// </summary>
[TestFixture]
public class SubmissionApiTests
{
    [Test]
    public async Task SubmitThenReplace_OwnSubmissionShowsNewVersion()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, DemoData.DemoStudentId);
        Guid assignmentId = await SavePublishedAssignmentAsync(factory, DemoData.ErsId, DateTimeOffset.UtcNow.AddDays(7));
        string url = "/api/assignments/" + assignmentId + "/submissions";

        // 1. Student predaje prvu verziju.
        var first = new SubmissionRequest();
        first.Text = "Prva verzija";
        var submitted = await client.PostAsJsonAsync(url, first);
        Assert.That(submitted.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        // 2. Student menja predaju novom verzijom sa prilogom.
        var attachment = new AttachmentRequest();
        attachment.FileName = "rad.pdf";
        attachment.FileType = "application/pdf";
        attachment.Size = 1024;

        var second = new SubmissionRequest();
        second.Text = "Nova verzija";
        second.Attachments = new List<AttachmentRequest>();
        second.Attachments.Add(attachment);

        var replaced = await client.PutAsJsonAsync(url + "/me", second);
        Assert.That(replaced.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        // 3. Pregled sopstvene predaje sada prikazuje novu verziju.
        var shown = await client.GetAsync(url + "/me");
        string body = await shown.Content.ReadAsStringAsync();

        Assert.That(shown.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(body, Does.Contain("Nova verzija"));
        Assert.That(body, Does.Contain("rad.pdf"));
    }

    [Test]
    public async Task Submit_StudentWithoutActiveMembership_IsForbiddenAndNothingIsSaved()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, DemoData.DemoStudentId);

        // Zadatak je na izvođenju na kom demo student nije upisan.
        Guid assignmentId = await SavePublishedAssignmentAsync(factory, Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7));

        var request = new SubmissionRequest();
        request.Text = "Moj rad";
        var response = await client.PostAsJsonAsync("/api/assignments/" + assignmentId + "/submissions", request);

        var repository = factory.Services.GetRequiredService<ISubmissionRepository>();
        Submission? saved = await repository.FindCurrentAsync(assignmentId, DemoData.DemoStudentId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(saved, Is.Null);
    }

    [Test]
    public async Task Replace_WithoutOwnSubmission_ReturnsNotFound()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, DemoData.DemoStudentId);
        Guid assignmentId = await SavePublishedAssignmentAsync(factory, DemoData.ErsId, DateTimeOffset.UtcNow.AddDays(7));

        // Student nije ništa predao, pa nema šta da zameni.
        var request = new SubmissionRequest();
        request.Text = "Nova verzija";
        var response = await client.PutAsJsonAsync("/api/assignments/" + assignmentId + "/submissions/me", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Replace_AfterDeadline_IsRejectedAndPreviousSubmissionStays()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, DemoData.DemoStudentId);

        // Rok je istekao juče, a student ima ranije predat rad.
        Guid assignmentId = await SavePublishedAssignmentAsync(factory, DemoData.ErsId, DateTimeOffset.UtcNow.AddDays(-1));
        var previous = Submission.Create(Guid.NewGuid(), assignmentId, DemoData.DemoStudentId, "Prva verzija", null,
            DateTimeOffset.UtcNow.AddDays(-2)).Value!;
        var repository = factory.Services.GetRequiredService<ISubmissionRepository>();
        await repository.AddAsync(previous);

        var request = new SubmissionRequest();
        request.Text = "Zakasnela verzija";
        var response = await client.PutAsJsonAsync("/api/assignments/" + assignmentId + "/submissions/me", request);
        Submission? current = await repository.FindCurrentAsync(assignmentId, DemoData.DemoStudentId);

        // Zamena je odbijena, a stara predaja je i dalje važeća.
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(current, Is.SameAs(previous));
    }

    [Test]
    public async Task Submit_RequiresAuthentication()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        // Nema prijave, pa API odbija zahtev.
        var request = new SubmissionRequest();
        request.Text = "Moj rad";
        var response = await client.PostAsJsonAsync("/api/assignments/" + Guid.NewGuid() + "/submissions", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    // Pomoćna metoda: pravi objavljen zadatak u evidenciji zadataka (ST-011) i vraća njegov Id.
    private static async Task<Guid> SavePublishedAssignmentAsync(
        WebApplicationFactory<Program> factory, Guid offeringId, DateTimeOffset deadline)
    {
        Guid assignmentId = Guid.NewGuid();
        Assignment assignment = Assignment.CreateDraft(assignmentId, offeringId, "Zadatak", "Opis", "Uputstvo", deadline).Value!;
        assignment.Publish();

        var assignments = factory.Services.GetRequiredService<IAssignmentRepository>();
        await assignments.SaveAsync(assignment);
        return assignmentId;
    }

    // Pomoćna metoda: demo prijava preko zaglavlja X-Demo-UserId.
    private static void LoginAs(HttpClient client, Guid userId)
    {
        client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, userId.ToString());
    }
}
