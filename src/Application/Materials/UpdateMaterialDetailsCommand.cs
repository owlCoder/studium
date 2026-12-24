namespace Application.Materials;

/// <summary>
/// Zahtev za izmenu naziva i opisa materijala (ST-009, US-02).
/// </summary>
public sealed class UpdateMaterialDetailsCommand
{
    public UpdateMaterialDetailsCommand(Guid requestingUserId, Guid materialId, string name, string? description)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
        Name = name;
        Description = description;
    }

    /// <summary>
    /// Korisnik koji menja materijal; mora pripadati nastavnom osoblju izvođenja materijala (ST-005).
    /// </summary>
    public Guid RequestingUserId { get; }

    public Guid MaterialId { get; }
    public string Name { get; }
    public string? Description { get; }
}
