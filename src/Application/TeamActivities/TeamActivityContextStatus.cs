namespace Application.TeamActivities;

/// <summary>
/// Ishod razrešavanja oznake konteksta. Implementacije ne bacaju izuzetke;
/// neuspeh, dvosmislenost i otkazivanje vraćaju se kao status.
/// </summary>
public enum TeamActivityContextStatus
{
    Found,
    NotFound,
    Ambiguous,
    Canceled
}
