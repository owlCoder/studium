using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// Stanje izvođenja kako ga ST-004 nudi drugim delovima sistema (npr. ST-007 pregled korisnika).
/// Sadrži samo ono što je drugima potrebno: koje izvođenje, u kom je stanju i da li je arhivirano.
/// Stanje (U pripremi, Aktivno, Završeno) i arhiviranje su odvojeni, kao u ST-004 i ST-091.
/// </summary>
public sealed record OfferingStatus(
    Guid OfferingId,
    OfferingState State,
    bool IsArchived);
