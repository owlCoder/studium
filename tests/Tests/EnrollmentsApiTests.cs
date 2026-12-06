using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Api.Authentication;
using Application.DTOs;
using Domain.Enrollments;
using Infrastructure.Demo;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Tests;

[TestFixture]
public class EnrollmentsApiTests
{
    private static readonly Guid ActiveEnrollmentId = Guid.Parse("eeeeeeee-0000-0000-0000-000000000001");
    private static readonly Guid OibEnrollmentId = Guid.Parse("eeeeeeee-0000-0000-0000-000000000003");
    private static readonly Guid EndedStudentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");
    private static readonly DateTimeOffset DemoEnrolledAt = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static string EnrollmentsUrl(Guid offeringId) => $"/api/offerings/{offeringId}/enrollments";

    private static string TerminateUrl(Guid offeringId, Guid enrollmentId) =>
        $"{EnrollmentsUrl(offeringId)}/{enrollmentId}/terminate";

    private void LoginAs(string userId)
    {
        _client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, userId);
    }


    [Test]
    public async Task Host_Starts_WithRegisteredAuthentication()
    {
        var response = await _client.GetAsync("/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }


    [Test]
    public async Task Get_ReturnsUnauthorized_WithoutUser()
    {
        var response = await _client.GetAsync(EnrollmentsUrl(DemoData.ErsId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Get_ReturnsUnauthorized_WithInvalidUserId()
    {
        LoginAs("nije-guid");

        var response = await _client.GetAsync(EnrollmentsUrl(DemoData.ErsId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Patch_ReturnsUnauthorized_WithoutUser()
    {
        var response = await _client.PatchAsync(TerminateUrl(DemoData.ErsId, ActiveEnrollmentId), null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Get_ReturnsUnauthorized_OutsideKt1TestHost()
    {
        using var productionFactory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = productionFactory.CreateClient();
        client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, DemoData.ErsTeacherId.ToString());

        var response = await client.GetAsync(EnrollmentsUrl(DemoData.ErsId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized),
            "Demo autentifikacija ne sme raditi van KT1 test hosta.");
    }


    [Test]
    public async Task Get_ReturnsForbidden_ForTeacherNotAssignedToOffering()
    {
        LoginAs(DemoData.ErsTeacherId.ToString());

        var response = await _client.GetAsync(EnrollmentsUrl(DemoData.OibId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Patch_ReturnsForbidden_ForTeacherNotAssignedToOffering()
    {
        LoginAs(Guid.NewGuid().ToString());

        var response = await _client.PatchAsync(TerminateUrl(DemoData.ErsId, ActiveEnrollmentId), null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }


    [Test]
    public async Task Get_ReturnsActiveAndEndedEnrollments_WithEnrolledAtAndStatus()
    {
        LoginAs(DemoData.ErsTeacherId.ToString());

        var response = await _client.GetAsync(EnrollmentsUrl(DemoData.ErsId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<List<StudentEnrollmentDto>>();
        Assert.That(body, Has.Count.EqualTo(3), "Spisak sadrži dva aktivna i jedno prekinuto članstvo na ERS.");
        Assert.That(body!.FindAll(e => e.Status == "Active"), Has.Count.EqualTo(2));

        var ended = body.Find(e => e.StudentId == EndedStudentId);
        Assert.That(ended, Is.Not.Null, "Prekinuto članstvo ostaje na spisku.");
        Assert.That(ended!.Status, Is.EqualTo("Ended"));
        Assert.That(ended.IsActive, Is.False);
        Assert.That(body.TrueForAll(e => e.EnrolledAt == DemoEnrolledAt), Is.True,
            "Svaka stavka nosi datum upisa.");
    }

    [Test]
    public async Task Patch_TerminatesEnrollment_AndKeepsItInListAsEnded()
    {
        LoginAs(DemoData.ErsTeacherId.ToString());

        var patch = await _client.PatchAsync(TerminateUrl(DemoData.ErsId, ActiveEnrollmentId), null);
        Assert.That(patch.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var list = await _client.GetFromJsonAsync<List<StudentEnrollmentDto>>(EnrollmentsUrl(DemoData.ErsId));
        Assert.That(list, Has.Count.EqualTo(3), "Prekid ne briše zapis.");
        var terminated = list!.Find(e => e.EnrollmentId == ActiveEnrollmentId);
        Assert.That(terminated, Is.Not.Null);
        Assert.That(terminated!.Status, Is.EqualTo("Ended"));
        Assert.That(terminated.EnrolledAt, Is.EqualTo(DemoEnrolledAt), "Datum upisa ostaje nepromenjen.");
    }

    [Test]
    public async Task Patch_ReturnsConflict_WhenEnrollmentIsAlreadyEnded()
    {
        LoginAs(DemoData.ErsTeacherId.ToString());
        var first = await _client.PatchAsync(TerminateUrl(DemoData.ErsId, ActiveEnrollmentId), null);
        Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var second = await _client.PatchAsync(TerminateUrl(DemoData.ErsId, ActiveEnrollmentId), null);

        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var error = await second.Content.ReadFromJsonAsync<MessageBody>();
        Assert.That(error!.Message, Is.EqualTo(EnrollmentErrors.AlreadyEnded));

        var list = await _client.GetFromJsonAsync<List<StudentEnrollmentDto>>(EnrollmentsUrl(DemoData.ErsId));
        Assert.That(list, Has.Count.EqualTo(3), "Odbijen prekid ne menja spisak.");
        Assert.That(list!.Find(e => e.EnrollmentId == ActiveEnrollmentId)!.Status, Is.EqualTo("Ended"));
    }

    [Test]
    public async Task Patch_ReturnsNotFound_ForUnknownEnrollment()
    {
        LoginAs(DemoData.ErsTeacherId.ToString());

        var response = await _client.PatchAsync(TerminateUrl(DemoData.ErsId, Guid.NewGuid()), null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Patch_ReturnsNotFound_ForEnrollmentOfOtherOffering()
    {
        LoginAs(DemoData.ErsTeacherId.ToString());

        // Članstvo pripada OIB-u, a zahtev ide preko ERS-a, gde je nastavnik angažovan.
        var response = await _client.PatchAsync(TerminateUrl(DemoData.ErsId, OibEnrollmentId), null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private sealed record MessageBody(string Message);
}
