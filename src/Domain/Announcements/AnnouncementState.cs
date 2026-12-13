namespace Domain.Announcements;

/// <summary>
/// US-8.1
/// Vrednosti počinju od 1, pa podrazumevana vrednost 0 nije ni jedno ispravno stanje.
/// </summary>
public enum AnnouncementState
{
    Draft = 1,      // Nacrt: vidi ga samo osoblje
    Published = 2,  // Objavljeno: vide ga studenti
    Withdrawn = 3   // Povučeno: zapis ostaje, studenti ga više ne vide
}
