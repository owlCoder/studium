using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Acceptance.ApiFlow;

/// <summary>
/// Koraci nastavnika kroz aplikaciju, za testove prihvatanja celog toka
/// (ST-031 i ST-032). Svaki korak ide preko HTTP-a, kao iz prave aplikacije.
/// </summary>
internal static class FlowSteps
{
    public static readonly DateTime VezbeStart = new(2026, 11, 7, 10, 0, 0);
    public static readonly DateTime VezbeEnd = new(2026, 11, 7, 11, 30, 0);

    public static async Task<SessionResponse> CreateVezbeAsync(HttpClient client, Guid offeringId, Guid? groupId)
    {
        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", offeringId, groupId, VezbeStart, VezbeEnd, "Učionica 101"));
        Assert.That((int)response.StatusCode, Is.EqualTo(201), "Unos termina nije uspeo.");
        return (await response.Content.ReadFromJsonAsync<SessionResponse>())!;
    }

    public static async Task<HttpResponseMessage> MarkHeldAsync(HttpClient client, Guid sessionId) =>
        await client.PostAsync($"/sessions/{sessionId}/held", null);

    public static async Task<HttpResponseMessage> CancelAsync(HttpClient client, Guid sessionId) =>
        await client.PostAsync($"/sessions/{sessionId}/cancel", null);

    public static async Task<HttpResponseMessage> RecordAsync(
        HttpClient client, Guid sessionId, Guid studentId, string state) =>
        await client.PutAsJsonAsync(
            $"/sessions/{sessionId}/attendance/{studentId}", new RecordAttendanceRequest(state, null));

    public static async Task<HttpResponseMessage> SheetAsync(HttpClient client, Guid sessionId) =>
        await client.GetAsync($"/sessions/{sessionId}/attendance");

    public static async Task<SessionsForDayResponse> DayAsync(HttpClient client, Guid offeringId) =>
        (await client.GetFromJsonAsync<SessionsForDayResponse>(
            $"/offerings/{offeringId}/sessions?date={DateOnly.FromDateTime(VezbeStart):yyyy-MM-dd}"))!;
}
