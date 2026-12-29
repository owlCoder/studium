using Application.Access;
using Domain.Search;

namespace Application.Search;

/// <summary>
/// Zahtev za pretragu sadržaja (ST-018, KT2 US-15): ko traži, šta traži,
/// opciono na kom izvođenju i u kojim vrstama sadržaja.
/// </summary>
/// <param name="User">Prijavljeni korisnik; od njega zavisi šta sme da vidi.</param>
/// <param name="Text">Tekst koji se traži u nazivu i opisu.</param>
/// <param name="OfferingId">Ako je zadato, traži se samo na tom izvođenju.</param>
/// <param name="Types">Ako je zadato, traže se samo te vrste sadržaja; prazno znači sve.</param>
/// <param name="Page">Tražena strana rezultata, od 1 (sprint 3, US-05).</param>
public sealed record SearchContentRequest(
    UserContext? User,
    string? Text,
    Guid? OfferingId = null,
    IReadOnlyCollection<ContentType>? Types = null,
    int Page = 1);
