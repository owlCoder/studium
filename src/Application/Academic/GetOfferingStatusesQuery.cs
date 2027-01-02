using Application.Access;

namespace Application.Academic;

/// <summary>Zahtev za stanje izvođenja: ko traži i za koja izvođenja.</summary>
public sealed record GetOfferingStatusesQuery(
    UserContext RequestedBy,
    IReadOnlyCollection<Guid> OfferingIds);
