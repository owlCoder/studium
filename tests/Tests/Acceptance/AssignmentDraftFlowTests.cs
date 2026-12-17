using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Assignments;
using Application.Engagements;
using Application.Enrollments;
using Application.Interfaces;
using Application.Submissions;
using Application.Users;
using Domain.Activities;
using Domain.Assignments;
using Domain.Staff;
using Domain.Users;
using Infrastructure.Activities;
using Infrastructure.Identity;
using Infrastructure.Repositories;
using Infrastructure.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace Tests.Acceptance;

// Stvarni API, autentifikacija sesijom i DI; svi identiteti i evidencije su sintetički.
[TestFixture]
public sealed class AssignmentDraftFlowTests
{
    private readonly Guid _offering = Guid.NewGuid();
    private readonly Guid _otherOffering = Guid.NewGuid();
    private readonly Guid _teacher = Guid.NewGuid();
    private readonly Guid _otherTeacher = Guid.NewGuid();
    private readonly Guid _assistant = Guid.NewGuid();
    private readonly Guid _student = Guid.NewGuid();
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _teacherClient = null!;
    private HttpClient _otherTeacherClient = null!;
    private HttpClient _assistantClient = null!;
    private HttpClient _studentClient = null!;
    private readonly List<HttpClient> _clients = new();
    private Memberships _memberships = null!;
    private Guid _enrollmentId;
    private Staff _staff = null!;
    private Clock _clock = null!;

    [SetUp]
    public async Task SetUp()
    {
        _memberships = new Memberships(_student, _offering);
        _staff = new Staff();
        _staff.Rows[_teacher] = new[] { new TeachingOfferingDto(_offering, "Test", "2026/27", Responsibility.Teacher) };
        _staff.Rows[_otherTeacher] = new[] { new TeachingOfferingDto(_otherOffering, "Drugi", "2026/27", Responsibility.Teacher) };
        _staff.Rows[_assistant] = new[] { new TeachingOfferingDto(_offering, "Test", "2026/27", Responsibility.Assistant) };
        _clock = new Clock();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IStudentOfferingsReader>();
                services.AddSingleton<IStudentOfferingsReader>(_memberships);
                services.RemoveAll<IStaffOfferingsReader>();
                services.AddSingleton<IStaffOfferingsReader>(_staff);
                services.RemoveAll<IOfferingAccessReader>();
                services.AddSingleton<IOfferingAccessReader>(
                    new InMemoryOfferingAccessReader(new[] { (_teacher, _offering) }));
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(_clock);
                services.RemoveAll<IUserRepository>();
                var student = new User(_student, "Test", "Student", "test-student", UserRole.Student);
                student.Activate(_clock.GetUtcNow());
                services.AddSingleton<IUserRepository>(new InMemoryUserRepository(new[]
                {
                    student
                }));
            });
        });
        _teacherClient = Client(_teacher);
        _otherTeacherClient = Client(_otherTeacher);
        _assistantClient = Client(_assistant);
        _studentClient = Client(_student);
        _enrollmentId = await EnrollStudent();
    }

    [TearDown]
    public async Task TearDown()
    {
        foreach (var client in _clients) client.Dispose();
        _clients.Clear();
        await _factory.DisposeAsync();
    }

    private HttpClient Client(Guid userId)
    {
        var client = _factory.CreateClient();
        // Kreirana testna sesija; ne čitaju se niti ispisuju postojeći tokeni.
        var session = $"synthetic-test-{Guid.NewGuid():N}";
        _factory.Services.GetRequiredService<InMemoryAccountStatusReader>().Activate(userId);
        _factory.Services.GetRequiredService<InMemorySessionReader>().Register(session, userId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session);
        _clients.Add(client);
        return client;
    }

    private string Draft(Guid id, Guid? offering = null) => $"/api/offerings/{offering ?? _offering}/assignments/{id}/draft";
    private string StudentList => $"/api/student/izvodjenja/{_offering}/assignments";
    private static string Submit(Guid id) => $"/api/assignments/{id}/submissions";

    private async Task<Guid> EnrollStudent()
    {
        using var response = await _teacherClient.PostAsJsonAsync("/api/enrollments",
            new { courseExecutionId = _offering, studentId = _student });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var enrollment = await response.Content.ReadFromJsonAsync<JsonElement>();
        return enrollment.GetProperty("id").GetGuid();
    }

    private async Task<Guid> Create(bool complete = false, DateTimeOffset? deadline = null)
    {
        using var response = await _teacherClient.PostAsJsonAsync($"/api/offerings/{_offering}/assignments", new
        {
            title = "Prvi naziv", description = complete ? "Opis" : null,
            instructions = complete ? "Uputstvo" : null, deadline
        });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        return data.GetProperty("assignmentId").GetGuid();
    }

    private async Task Publish(Guid id)
    {
        var repository = _factory.Services.GetRequiredService<IAssignmentRepository>();
        var result = await ((IAssignmentPublicationWriter)repository).PublishAsync(id);
        Assert.That(result.IsSuccess, Is.True, result.Error);
    }

    private async Task AssertNoSubmission(Guid id) => Assert.That(
        await _factory.Services.GetRequiredService<ISubmissionRepository>().FindCurrentAsync(id, _student), Is.Null);

    [Test]
    public async Task CreatedAndEditedDraft_IsHiddenFromStudentListDirectLinksAndSubmission()
    {
        var id = await Create();
        var change = new { title = "Dopunjen naziv", description = "Opis", instructions = "Novo uputstvo", deadline = (DateTimeOffset?)null };
        using var update = await _teacherClient.PutAsJsonAsync(Draft(id), change);
        Assert.That(update.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        var reopened = await _teacherClient.GetFromJsonAsync<JsonElement>(Draft(id));
        Assert.Multiple(() =>
        {
            Assert.That(reopened.GetRawText(), Is.EqualTo(updated.GetRawText()));
            Assert.That(reopened.GetProperty("id").GetGuid(), Is.EqualTo(id));
            Assert.That(reopened.GetProperty("courseOfferingId").GetGuid(), Is.EqualTo(_offering));
            Assert.That(reopened.GetProperty("status").GetString(), Is.EqualTo("Draft"));
            Assert.That(reopened.GetProperty("deadline").ValueKind, Is.EqualTo(JsonValueKind.Null));
        });

        Assert.That((await _studentClient.GetFromJsonAsync<JsonElement>(StudentList)).GetArrayLength(), Is.Zero);
        Assert.That((await _studentClient.GetAsync($"{StudentList}/{id}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _studentClient.GetAsync(Draft(id))).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _studentClient.GetAsync($"/offerings/{_offering}/assignments/{id}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        using var submission = await _studentClient.PostAsJsonAsync(Submit(id), new { text = "Pokušaj" });
        Assert.That(submission.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await AssertNoSubmission(id);
    }

    [Test]
    public async Task RejectedEdits_KeepAllPreviouslySavedData()
    {
        var id = await Create(true, _clock.GetUtcNow().AddDays(1));
        var before = await _teacherClient.GetStringAsync(Draft(id));
        Assert.That((await _teacherClient.GetAsync($"/offerings/{_offering}/assignments/{id}")).StatusCode,
            Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await _studentClient.GetAsync($"/offerings/{_offering}/assignments/{id}")).StatusCode,
            Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _teacherClient.PutAsJsonAsync(Draft(id), new { title = " " })).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await _otherTeacherClient.GetAsync(Draft(id))).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _otherTeacherClient.PutAsJsonAsync(Draft(id), new { title = "Tuđe" })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _studentClient.PutAsJsonAsync(Draft(id), new { title = "Student" })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _teacherClient.PutAsJsonAsync(Draft(id, _otherOffering), new { title = "Drugo izvođenje" })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await _teacherClient.GetStringAsync(Draft(id)), Is.EqualTo(before));
    }

    [Test]
    public async Task AssistantCanPrepareAssignedDraft_RevocationTakesEffectOnNextRequest()
    {
        var id = await Create();
        Assert.That((await _assistantClient.GetAsync(Draft(id))).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await _assistantClient.PutAsJsonAsync(Draft(id), new { title = "Asistentova priprema" })).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var before = await _teacherClient.GetStringAsync(Draft(id));
        _staff.Rows.Remove(_assistant);
        Assert.That((await _assistantClient.GetAsync(Draft(id))).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await _assistantClient.PutAsJsonAsync(Draft(id), new { title = "Posle opoziva" })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await _teacherClient.GetStringAsync(Draft(id)), Is.EqualTo(before));
    }

    [Test]
    public async Task PublishedTaskAndSavedSubmission_AreReadFromSameSourcesEverywhere()
    {
        var id = await Create(true, _clock.GetUtcNow().AddDays(1));
        await Publish(id);
        var list = await _studentClient.GetFromJsonAsync<JsonElement>(StudentList);
        Assert.That(list.EnumerateArray().Single().GetProperty("id").GetGuid(), Is.EqualTo(id));
        Assert.That((await _studentClient.GetAsync($"{StudentList}/{id}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var before = await _studentClient.GetFromJsonAsync<JsonElement>("/pocetna");
        Assert.That(before.GetProperty("enrolled")[0].GetProperty("openActivities").GetInt32(), Is.EqualTo(1));

        using var submitted = await _studentClient.PostAsJsonAsync(Submit(id), new
        {
            text = "Moj rad", studentId = _otherTeacher,
            attachments = new[] { new { fileName = "rad.txt", fileType = "text/plain", size = 10 } }
        });
        Assert.That(submitted.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var saved = await _factory.Services.GetRequiredService<ISubmissionRepository>().FindCurrentAsync(id, _student);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.StudentId, Is.EqualTo(_student));
        Assert.That(saved.SubmittedAt, Is.EqualTo(_clock.GetUtcNow()));
        Assert.That(saved.Attachments.Single().FileName, Is.EqualTo("rad.txt"));
        var own = await _studentClient.GetFromJsonAsync<JsonElement>($"/api/assignments/{id}/submissions/me");
        Assert.That(own.GetProperty("text").GetString(), Is.EqualTo("Moj rad"));
        Assert.That(own.GetProperty("attachments")[0].GetProperty("size").GetInt64(), Is.EqualTo(10));
        var after = await _studentClient.GetFromJsonAsync<JsonElement>("/pocetna");
        Assert.That(after.GetProperty("enrolled")[0].GetProperty("openActivities").GetInt32(), Is.Zero);

        Assert.That((await _studentClient.PostAsJsonAsync(Submit(id), new { text = "Duplikat" })).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await _factory.Services.GetRequiredService<ISubmissionRepository>().FindCurrentAsync(id, _student), Is.SameAs(saved));
        Assert.That((await _teacherClient.PutAsJsonAsync(Draft(id), new { title = "Nazad u nacrt" })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task AssignmentLifecycle_PublishesEditsAndClosesThroughApi()
    {
        var id = await Create(true, _clock.GetUtcNow().AddDays(1));
        var url = $"/api/assignments/{id}";
        using var closeDraft = await _teacherClient.PostAsync($"{url}/close", null);
        using var foreignPublish = await _otherTeacherClient.PostAsync($"{url}/publish", null);
        using var publish = await _teacherClient.PostAsync($"{url}/publish", null);
        Assert.That(closeDraft.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(foreignPublish.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(publish.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        using var submission = await _studentClient.PostAsJsonAsync(Submit(id), new { text = "Moj rad" });
        Assert.That(submission.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        using var unauthorizedEdit = await _studentClient.PatchAsJsonAsync($"{url}/description", new { description = "Tuđi opis" });
        using var invalidEdit = await _teacherClient.PatchAsJsonAsync($"{url}/description", new { description = "" });
        Assert.That(unauthorizedEdit.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(invalidEdit.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        foreach (var description in new[] { "Prva izmena", "Druga izmena" })
        {
            _clock.Now = _clock.Now.AddMinutes(1);
            using var edit = await _teacherClient.PatchAsJsonAsync($"{url}/description", new { description });
            Assert.That(edit.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

            var details = await _studentClient.GetFromJsonAsync<JsonElement>($"{StudentList}/{id}");
            Assert.That(details.GetProperty("description").GetString(), Is.EqualTo(description));
            Assert.That(details.GetProperty("descriptionEditedAt").GetDateTimeOffset(), Is.EqualTo(_clock.Now));
        }

        var lastEdit = _clock.Now;
        _clock.Now = _clock.Now.AddMinutes(1);
        using var noOp = await _teacherClient.PatchAsJsonAsync($"{url}/description", new { description = "Druga izmena" });
        Assert.That(noOp.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        using var close = await _teacherClient.PostAsync($"{url}/close", null);
        Assert.That(close.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        _clock.Now = _clock.Now.AddDays(2);
        using var closedEdit = await _teacherClient.PatchAsJsonAsync($"{url}/description", new { description = "Posle zatvaranja" });
        Assert.That(closedEdit.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var closedList = await _studentClient.GetFromJsonAsync<JsonElement>(StudentList);
        var closed = await _studentClient.GetFromJsonAsync<JsonElement>($"{StudentList}/{id}");
        Assert.That(closedList.EnumerateArray().Single().GetProperty("status").GetString(), Is.EqualTo("Closed"));
        Assert.That(closed.GetProperty("status").GetString(), Is.EqualTo("Closed"));
        Assert.That(closed.GetProperty("description").GetString(), Is.EqualTo("Druga izmena"));
        Assert.That(closed.GetProperty("descriptionEditedAt").GetDateTimeOffset(), Is.EqualTo(lastEdit));
    }

    [Test]
    public async Task EditingOnlyDraftTitle_KeepsTheLastDescriptionEditTime()
    {
        var deadline = _clock.GetUtcNow().AddDays(1);
        var id = await Create(true, deadline);
        var timeOfEdit = _clock.Now;
        using var edit = await _assistantClient.PatchAsJsonAsync(
            $"/api/assignments/{id}/description", new { description = "Opis izmenjen u nacrtu" });
        Assert.That(edit.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        _clock.Now = _clock.Now.AddMinutes(1);
        using var rename = await _teacherClient.PutAsJsonAsync(Draft(id), new
        {
            title = "Novi naziv",
            description = "Opis izmenjen u nacrtu",
            instructions = "Uputstvo",
            deadline
        });
        Assert.That(rename.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await Publish(id);

        var details = await _studentClient.GetFromJsonAsync<JsonElement>($"{StudentList}/{id}");
        Assert.That(details.GetProperty("descriptionEditedAt").GetDateTimeOffset(), Is.EqualTo(timeOfEdit));
    }

    [Test]
    public async Task TerminatingAndRenewingEnrollment_ImmediatelyChangesStudentAssignmentAccess()
    {
        var id = await Create(true, _clock.GetUtcNow().AddDays(1));
        await Publish(id);

        using var termination = await _teacherClient.PatchAsync(
            $"/api/offerings/{_offering}/enrollments/{_enrollmentId}/terminate", null);
        Assert.That(termination.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        // Početna strana i dalje koristi sopstveni probni izvor. On ne sme da odobri US-08.
        using var listAfterTermination = await _studentClient.GetAsync(StudentList);
        using var detailsAfterTermination = await _studentClient.GetAsync($"{StudentList}/{id}");
        Assert.That(listAfterTermination.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(detailsAfterTermination.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        await EnrollStudent();
        using var listAfterEnrollment = await _studentClient.GetAsync(StudentList);
        using var detailsAfterEnrollment = await _studentClient.GetAsync($"{StudentList}/{id}");
        Assert.That(listAfterEnrollment.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(detailsAfterEnrollment.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task RevokedMembership_BlocksSubmission()
    {
        var id = await Create(true, _clock.GetUtcNow().AddDays(1));
        await Publish(id);
        _memberships.Active = false;
        Assert.That((await _studentClient.PostAsJsonAsync(Submit(id), new { text = "Pokušaj" })).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await AssertNoSubmission(id);
    }

    [TestCase(0, HttpStatusCode.Created)]
    [TestCase(1, HttpStatusCode.Conflict)]
    public async Task SubmissionDeadline_IsInclusive(long ticksAfterDeadline, HttpStatusCode expected)
    {
        var deadline = _clock.GetUtcNow();
        var id = await Create(true, deadline);
        await Publish(id);
        _clock.Now = deadline.AddTicks(ticksAfterDeadline);
        Assert.That((await _studentClient.PostAsJsonAsync(Submit(id), new { text = "Rad" })).StatusCode, Is.EqualTo(expected));
        if (expected != HttpStatusCode.Created) await AssertNoSubmission(id);
    }

    [Test]
    public async Task InvalidSubmissionAndNonStudentIdentity_DoNotSaveWork()
    {
        var id = await Create(true, _clock.GetUtcNow().AddDays(1));
        await Publish(id);
        Assert.That((await _studentClient.PostAsJsonAsync(Submit(id), new { text = " " })).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await _studentClient.PostAsJsonAsync(Submit(id), new { text = "Rad", attachments = new[] { new { fileName = "", fileType = "txt", size = 1 } } })).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await _teacherClient.PostAsJsonAsync(Submit(id), new { text = "Nastavnik" })).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        using var anonymous = _factory.CreateClient();
        Assert.That((await anonymous.GetAsync(StudentList)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await anonymous.GetAsync(Draft(id))).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await anonymous.PostAsJsonAsync(Submit(id), new { text = "Anoniman" })).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        await AssertNoSubmission(id);
    }

    [Test]
    public async Task LegacyActivityCannotExposeDraftFromAuthoritativeAssignmentStore()
    {
        var id = await Create();
        _factory.Services.GetRequiredService<InMemoryActivityStore>()
            .AddActivity(new Activity(id, _offering, "assignment", true, _clock.GetUtcNow().AddDays(1)));
        var home = await _studentClient.GetFromJsonAsync<JsonElement>("/pocetna");
        Assert.That(home.GetProperty("enrolled")[0].GetProperty("openActivities").GetInt32(), Is.Zero);
        Assert.That(home.GetProperty("enrolled")[0].GetProperty("openTasks").GetArrayLength(), Is.Zero);
        Assert.That((await _studentClient.GetFromJsonAsync<JsonElement>(StudentList)).GetArrayLength(), Is.Zero);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Memberships(Guid student, Guid offering) : IStudentOfferingsReader
    {
        public bool Active { get; set; } = true;
        public Task<IReadOnlyList<EnrolledOfferingDto>> ListActiveForStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<EnrolledOfferingDto>>(Active && studentId == student
                ? new[] { new EnrolledOfferingDto(offering, "Test", "2026/27") }
                : Array.Empty<EnrolledOfferingDto>());
    }

    private sealed class Staff : IStaffOfferingsReader
    {
        public Dictionary<Guid, TeachingOfferingDto[]> Rows { get; } = new();
        public Task<IReadOnlyList<TeachingOfferingDto>> ListActiveForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TeachingOfferingDto>>(Rows.GetValueOrDefault(userId) ?? Array.Empty<TeachingOfferingDto>());
    }
}
