namespace Application.TeamActivities;

public enum CreateTeamActivityStatus
{
    Created,
    ContextNotFound,
    InvalidRequest,
    Conflict,
    Canceled,
    Forbidden
}

public sealed record CreateTeamActivityResult(
    CreateTeamActivityStatus Status,
    TeamActivityListItem? TeamActivity = null,
    string? Error = null)
{
    public static CreateTeamActivityResult Created(TeamActivityListItem groupActivity) =>
        new(CreateTeamActivityStatus.Created, groupActivity);

    public static CreateTeamActivityResult ContextNotFound(string contextSlug) =>
        new(CreateTeamActivityStatus.ContextNotFound,
            Error: $"Kontekst aktivnosti sa oznakom \"{contextSlug}\" ne postoji.");

    public static CreateTeamActivityResult InvalidRequest(string message) =>
        new(CreateTeamActivityStatus.InvalidRequest, Error: message);

    public static CreateTeamActivityResult Conflict(string message) =>
        new(CreateTeamActivityStatus.Conflict, Error: message);

    public static CreateTeamActivityResult Forbidden() =>
        new(CreateTeamActivityStatus.Forbidden,
            Error: "Samo nastavno osoblje izvođenja može da kreira aktivnosti.");

    public static CreateTeamActivityResult Canceled() =>
        new(CreateTeamActivityStatus.Canceled,
            Error: "Zahtev je otkazan pre čuvanja aktivnosti.");
}
