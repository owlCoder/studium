namespace Application.Materials;

/// <summary>
/// Zahtev za pomeranje materijala za jedno mesto gore ili dole u njegovoj fascikli (ST-010, US-09).
/// Izvođenje i fascikla se ne šalju, nego se čitaju iz samog materijala, pa se pravo
/// ne može proveriti nad pogrešnim izvođenjem (ST-005).
/// </summary>
public sealed class ReorderMaterialCommand
{
    public ReorderMaterialCommand(Guid requestingUserId, Guid materialId, ReorderDirection direction)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
        Direction = direction;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
    public ReorderDirection Direction { get; }
}
