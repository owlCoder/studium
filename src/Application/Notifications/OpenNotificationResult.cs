using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Ishod otvaranja obaveštenja (ST-017, KT2 US-07 i US-08).
/// </summary>
public enum OpenNotificationOutcome
{
    /// <summary>Izvor je dostupan; korisnik može da pređe na njega.</summary>
    Opened,

    /// <summary>Obaveštenje ne postoji ili ne pripada korisniku.</summary>
    NotFound,

    /// <summary>Izvor je povučen ili više ne postoji.</summary>
    Withdrawn,

    /// <summary>Korisnik više nema pristup izvođenju (npr. prekinut upis).</summary>
    NoAccess,

    /// <summary>Skladište obaveštenja trenutno ne radi; ništa nije promenjeno (sprint 3, US-04).</summary>
    Unavailable
}

/// <summary>
/// Odgovor na otvaranje obaveštenja: izvor kada je dostupan, inače razlog.
/// Nikada ne otkriva sadržaj izvora kome korisnik nema pristup.
/// </summary>
public sealed class OpenNotificationResult
{
    public OpenNotificationOutcome Outcome { get; }
    public SourceReference? Source { get; }
    public string Message { get; }

    private OpenNotificationResult(OpenNotificationOutcome outcome, SourceReference? source, string message)
    {
        Outcome = outcome;
        Source = source;
        Message = message;
    }

    public static OpenNotificationResult Opened(SourceReference source) =>
        new(OpenNotificationOutcome.Opened, source, string.Empty);

    public static OpenNotificationResult NotFound() =>
        new(OpenNotificationOutcome.NotFound, null, "Obaveštenje nije pronađeno.");

    public static OpenNotificationResult Withdrawn() =>
        new(OpenNotificationOutcome.Withdrawn, null, "Sadržaj je povučen.");

    public static OpenNotificationResult NoAccess() =>
        new(OpenNotificationOutcome.NoAccess, null, "Više nemate pristup ovom predmetu.");

    public static OpenNotificationResult Unavailable() =>
        new(OpenNotificationOutcome.Unavailable, null, MyNotificationsResult.UnavailableMessage);
}
