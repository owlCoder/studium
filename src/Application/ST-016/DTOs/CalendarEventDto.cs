namespace Studium.Application.ST016.DTOs;

public sealed record CalendarEventDto(
    string Naziv,
    DateTime VremeRoka,
    string Tip,
    string Link,
    string? NapomenaProduzenja = null);