using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Zahtev da se primaocima zabeleži obaveštenje o jednom poslovnom događaju (ST-017, KT2 US-01).
/// </summary>
/// <param name="RecipientIds">Korisnici koji treba da dobiju obaveštenje.</param>
/// <param name="EventType">Vrsta događaja, npr. objavljen sadržaj.</param>
/// <param name="Source">Sadržaj na koji se obaveštenje odnosi.</param>
/// <param name="Summary">Kratak opis koji korisnik vidi u listi.</param>
/// <param name="EventKey">Jedinstveni ključ događaja; isti ključ znači isti događaj.</param>
public sealed record RecordNotificationCommand(
    IReadOnlyCollection<Guid> RecipientIds,
    NotificationEventType EventType,
    SourceReference Source,
    string Summary,
    string EventKey);
