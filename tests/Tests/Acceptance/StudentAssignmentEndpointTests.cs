using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Assignments;
using Domain.Assignments;
using Infrastructure.Demo;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Acceptance;

[TestFixture]
public sealed class StudentAssignmentEndpointTests
{
    private static readonly Guid EnrolledOffering = DemoActivities.ErsOfferingId;
    private static readonly Guid TerminatedOffering = Guid.Parse("33333333-0000-0000-0000-000000000003");
    private static readonly Guid SecondEnrolledOffering = Guid.Parse("33333333-0000-0000-0000-000000000002");
    private static readonly DateTimeOffset PastDeadline = new(2020, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private WebApplicationFactory<Program> _factory = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    [Test]
    public async Task List_ShowsOnlyPublishedAndClosedAssignmentsForRequestedOffering()
    {
        var published = await StoreAssignment(EnrolledOffering, AssignmentStatus.Published);
        var closed = await StoreAssignment(EnrolledOffering, AssignmentStatus.Closed);
        await StoreAssignment(EnrolledOffering, AssignmentStatus.Draft);
        await StoreAssignment(SecondEnrolledOffering, AssignmentStatus.Published);
        using var client = SignIn(DemoData.DemoStudentId);

        using var response = await client.GetAsync(Url(EnrolledOffering));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Headers.CacheControl?.NoStore, Is.True);
        var assignments = await response.Content.ReadFromJsonAsync<JsonElement[]>();

        Assert.That(assignments!.Select(item => item.GetProperty("id").GetGuid()),
            Is.EquivalentTo(new[] { published.Id, closed.Id }));
        var publishedItem = assignments!.Single(item => item.GetProperty("id").GetGuid() == published.Id);
        AssertFields(publishedItem, published);
    }

    [TestCase(AssignmentStatus.Published)]
    [TestCase(AssignmentStatus.Closed)]
    public async Task Details_ShowAllFieldsEvenAfterDeadline(AssignmentStatus status)
    {
        var assignment = await StoreAssignment(EnrolledOffering, status);
        using var client = SignIn(DemoData.DemoStudentId);

        using var response = await client.GetAsync(Url(EnrolledOffering, assignment.Id));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        AssertFields(await response.Content.ReadFromJsonAsync<JsonElement>(), assignment);
    }

    [Test]
    public async Task Details_HideDraftUnknownIdAndAssignmentFromDifferentOffering()
    {
        var draft = await StoreAssignment(EnrolledOffering, AssignmentStatus.Draft);
        var other = await StoreAssignment(SecondEnrolledOffering, AssignmentStatus.Published);
        using var client = SignIn(DemoData.DemoStudentId);

        foreach (var id in new[] { draft.Id, other.Id, Guid.NewGuid() })
        {
            using var response = await client.GetAsync(Url(EnrolledOffering, id));
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }
    }

    [Test]
    public async Task ListAndDetails_RejectTerminatedEnrollmentAndTeachingAccess()
    {
        var old = await StoreAssignment(TerminatedOffering, AssignmentStatus.Closed);
        var current = await StoreAssignment(EnrolledOffering, AssignmentStatus.Published);
        using var student = SignIn(DemoData.DemoStudentId);
        using var teacher = SignIn(DemoData.DemoTeacherId);

        await AssertDenied(student, old, HttpStatusCode.NotFound);
        await AssertDenied(teacher, current, HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ListAndDetails_RequireSessionEvenWhenRequestSuppliesStudentId()
    {
        var assignment = await StoreAssignment(EnrolledOffering, AssignmentStatus.Published);
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-UserId", DemoData.DemoStudentId.ToString());

        await AssertDenied(client, assignment, HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task List_ReturnsEmptyArrayForActiveEnrollmentWithoutAssignments()
    {
        using var client = SignIn(DemoData.DemoStudentId);

        using var response = await client.GetAsync(Url(EnrolledOffering));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.Content.ReadFromJsonAsync<JsonElement[]>(), Is.Empty);
    }

    private async Task<Assignment> StoreAssignment(Guid offeringId, AssignmentStatus status)
    {
        var assignment = Assignment.CreateDraft(Guid.NewGuid(), offeringId, "Naziv", "Opis", "Uputstvo", PastDeadline);
        if (status is AssignmentStatus.Published or AssignmentStatus.Closed)
            Assert.That(assignment.Publish(), Is.Null);
        if (status == AssignmentStatus.Closed)
            assignment.Close();

        await _factory.Services.GetRequiredService<IAssignmentRepository>().SaveAsync(assignment);
        return assignment;
    }

    private HttpClient SignIn(Guid userId)
    {
        var token = Guid.NewGuid().ToString("N");
        _factory.Services.GetRequiredService<InMemorySessionReader>().Register(token, userId);
        _factory.Services.GetRequiredService<InMemoryAccountStatusReader>().Activate(userId);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task AssertDenied(HttpClient client, Assignment assignment, HttpStatusCode expected)
    {
        using var list = await client.GetAsync(Url(assignment.CourseOfferingId));
        using var details = await client.GetAsync(Url(assignment.CourseOfferingId, assignment.Id));
        Assert.That(list.StatusCode, Is.EqualTo(expected));
        Assert.That(details.StatusCode, Is.EqualTo(expected));
    }

    private static void AssertFields(JsonElement item, Assignment assignment)
    {
        Assert.Multiple(() =>
        {
            Assert.That(item.GetProperty("id").GetGuid(), Is.EqualTo(assignment.Id));
            Assert.That(item.GetProperty("title").GetString(), Is.EqualTo(assignment.Title));
            Assert.That(item.GetProperty("description").GetString(), Is.EqualTo(assignment.Description));
            Assert.That(item.GetProperty("instructions").GetString(), Is.EqualTo(assignment.Instructions));
            Assert.That(item.GetProperty("deadline").GetDateTimeOffset(), Is.EqualTo(assignment.Deadline));
            Assert.That(item.GetProperty("status").GetString(), Is.EqualTo(assignment.Status.ToString()));
        });
    }

    private static string Url(Guid offeringId, Guid? assignmentId = null) =>
        assignmentId is null
            ? $"/api/student/izvodjenja/{offeringId}/assignments"
            : $"/api/student/izvodjenja/{offeringId}/assignments/{assignmentId}";
}
