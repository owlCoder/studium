namespace Application.Notifications;

/// <summary>
/// Događaj: nastavnik je promenio rok zadatka (ST-011) (ST-017, KT2 US-02).
/// </summary>
public sealed record DeadlineChangedEvent(
    Guid AssignmentId,
    Guid OfferingId,
    string AssignmentTitle,
    DateTimeOffset NewDeadline);
