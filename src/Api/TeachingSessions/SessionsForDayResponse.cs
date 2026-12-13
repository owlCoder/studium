using Application.TeachingSessions;

namespace Api.TeachingSessions;

/// <summary>
/// Termini izvođenja za izabrani dan (ST-031): aktivni (Planiran i Odrzan)
/// odvojeni od otkazanih, koji ostaju u istoriji.
/// </summary>
public sealed record SessionsForDayResponse(
    IReadOnlyList<SessionResponse> Active,
    IReadOnlyList<SessionResponse> Cancelled)
{
    public static SessionsForDayResponse From(SessionSearchResult result) => new(
        result.Active.OrderBy(s => s.StartsAt).Select(SessionResponse.From).ToArray(),
        result.History.OrderBy(s => s.StartsAt).Select(SessionResponse.From).ToArray());
}
