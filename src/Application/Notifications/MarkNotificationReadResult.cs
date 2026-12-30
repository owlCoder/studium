namespace Application.Notifications;

/// <summary>
/// Ishod označavanja obaveštenja kao pročitanog (ST-017, US-4).
/// </summary>
public enum MarkNotificationReadResult
{
    /// <summary>Obaveštenje je pročitano (sada ili ranije).</summary>
    Marked,

    /// <summary>Obaveštenje ne postoji ili ne pripada korisniku; ništa nije promenjeno.</summary>
    NotFound,

    /// <summary>Skladište obaveštenja trenutno ne radi; ništa nije promenjeno (sprint 3, US-04).</summary>
    Unavailable
}
