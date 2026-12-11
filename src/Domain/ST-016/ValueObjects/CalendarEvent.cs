namespace Studium.Domain.ST016.ValueObjects;

using Studium.Domain.ST016.Enums;

public sealed record CalendarEvent(
    Guid IzvorId,
    Guid IzvodjenjeId,
    string Naziv,
    DateTime Vreme,
    VrstaAktivnosti Vrsta,
    string UrlVeze,
    string? NapomenaProduzenja = null
);