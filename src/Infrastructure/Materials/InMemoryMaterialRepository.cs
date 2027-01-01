using Application.Materials;
using Domain.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Memorijski adapter za materijale; nema trajnog čuvanja podataka.
/// Služi do uvođenja baze (zahteva ADR, videti docs/architecture.md).
/// Čuva i vraća kopije, kao što bi radila baza: izmena učitanog materijala ne menja skladište
/// dok <see cref="UpdateAsync"/> ne uspe (npr. kada je zahtev u međuvremenu otkazan).
/// Kopija učitana pre tuđe izmene se ne čuva (<see cref="Material.Version"/>), da se ta izmena ne izgubi.
/// Postojanje fascikle se proverava pod istim zaključavanjem kao upis, zajedničkim sa fasciklama
/// (<see cref="InMemoryMaterialStore"/>).
/// Greške vraća kao <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class InMemoryMaterialRepository : IMaterialRepository
{
    private readonly InMemoryMaterialStore _store;

    /// <summary>Sopstveno skladište bez fascikli: materijali mogu biti samo u korenu izvođenja.</summary>
    public InMemoryMaterialRepository()
        : this(new InMemoryMaterialStore())
    {
    }

    /// <param name="store">Isto skladište mora dobiti i <see cref="InMemoryMaterialFolderRepository"/>.</param>
    public InMemoryMaterialRepository(InMemoryMaterialStore store)
    {
        _store = store;
    }

    public Task<MaterialResult<Unit>> AddAsync(Material material, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Cancelled());

        lock (_store.Gate)
        {
            if (_store.Materials.ContainsKey(material.Id))
            {
                return Task.FromResult(Failure(
                    "materijal.duplikat",
                    $"Materijal sa identifikatorom '{material.Id}' već postoji."));
            }

            // Fascikla je mogla biti uklonjena posle provere u slučaju upotrebe.
            if (!_store.IsFolderOnOffering(material.FolderId, material.CourseOfferingId))
                return Task.FromResult(FolderNotFound());

            var added = material.Copy();
            added.ChangeSortOrder(NextSortOrder(material.CourseOfferingId, material.FolderId));
            _store.Materials.Add(material.Id, added);
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    public Task<MaterialResult<Material>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(MaterialResult<Material>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Material()));

        lock (_store.Gate)
        {
            return Task.FromResult(_store.Materials.TryGetValue(id, out var material)
                ? MaterialResult<Material>.Success(material.Copy())
                : MaterialResult<Material>.Failure("materijal.nije_pronadjen", "Materijal ne postoji.", new Material()));
        }
    }

    public Task<MaterialResult<IReadOnlyList<Material>>> ListByOfferingAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(MaterialResult<IReadOnlyList<Material>>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", Array.Empty<Material>()));
        }

        lock (_store.Gate)
        {
            return Task.FromResult(MaterialResult<IReadOnlyList<Material>>.Success(
                _store.Materials.Values
                    .Where(m => m.CourseOfferingId == courseOfferingId)
                    .Select(m => m.Copy())
                    .ToArray()));
        }
    }

    public Task<MaterialResult<Unit>> UpdateAsync(Material material, CancellationToken cancellationToken = default) =>
        SaveAsync(material, material.FolderId, cancellationToken);

    public Task<MaterialResult<Unit>> MoveAsync(
        Material material,
        Guid targetFolderId,
        CancellationToken cancellationToken = default) =>
        SaveAsync(material, targetFolderId, cancellationToken);

    public Task<MaterialResult<Unit>> ReorderAsync(
        Guid id,
        ReorderDirection direction,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Cancelled());

        lock (_store.Gate)
        {
            if (!_store.Materials.TryGetValue(id, out var material))
                return Task.FromResult(Failure("materijal.nije_pronadjen", "Materijal ne postoji."));

            var level = OnLevel(material.CourseOfferingId, material.FolderId)
                .OrderBy(m => m.SortOrder)
                .ToArray();
            var index = Array.FindIndex(level, m => m.Id == id);
            var neighborIndex = direction == ReorderDirection.Up ? index - 1 : index + 1;

            if (neighborIndex < 0 || neighborIndex >= level.Length)
            {
                return Task.FromResult(Failure(
                    "materijal.na_granici_nivoa",
                    direction == ReorderDirection.Up
                        ? "Materijal je već prvi na svom nivou."
                        : "Materijal je već poslednji na svom nivou."));
            }

            // Menjaju se samo dva mesta, pa rupe u brojevima (posle premeštanja) ne smetaju.
            var neighbor = level[neighborIndex];
            var moved = material.CopyWithNextVersion();
            var movedNeighbor = neighbor.CopyWithNextVersion();
            moved.ChangeSortOrder(neighbor.SortOrder);
            movedNeighbor.ChangeSortOrder(material.SortOrder);
            _store.Materials[moved.Id] = moved;
            _store.Materials[movedNeighbor.Id] = movedNeighbor;
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    private Task<MaterialResult<Unit>> SaveAsync(
        Material material,
        Guid folderId,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Cancelled());

        lock (_store.Gate)
        {
            if (!_store.Materials.TryGetValue(material.Id, out var existing))
            {
                return Task.FromResult(Failure(
                    "materijal.nije_pronadjen",
                    $"Materijal sa identifikatorom '{material.Id}' ne postoji."));
            }

            // Čuvanje se ne ponavlja nad novom verzijom, jer bi pregazilo tuđu izmenu.
            if (existing.Version != material.Version)
            {
                return Task.FromResult(Failure(
                    "materijal.zastarela_verzija",
                    "Materijal je u međuvremenu izmenjen. Učitajte ga ponovo, pa ponovite izmenu."));
            }

            // Ista greška za nepostojeću fasciklu i fasciklu drugog izvođenja, da odgovor
            // ne otkriva da fascikla postoji na drugom izvođenju.
            if (!_store.IsFolderOnOffering(folderId, material.CourseOfferingId))
                return Task.FromResult(FolderNotFound());

            // Mesto uvek određuje skladište: u istoj fascikli ostaje isto, a u novoj je poslednje.
            var sortOrder = existing.FolderId == folderId
                ? existing.SortOrder
                : NextSortOrder(material.CourseOfferingId, folderId);

            var saved = material.CopyWithNextVersion();
            saved.MoveToFolder(folderId, sortOrder);
            _store.Materials[material.Id] = saved;
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    // Poziva se samo unutar zaključavanja.
    private IEnumerable<Material> OnLevel(Guid courseOfferingId, Guid folderId) =>
        _store.Materials.Values.Where(m => m.CourseOfferingId == courseOfferingId && m.FolderId == folderId);

    // Najveći + 1, a ne broj materijala: posle premeštanja ostaju rupe u brojevima.
    private int NextSortOrder(Guid courseOfferingId, Guid folderId) =>
        OnLevel(courseOfferingId, folderId).Select(m => m.SortOrder).DefaultIfEmpty(-1).Max() + 1;

    private static MaterialResult<Unit> FolderNotFound() =>
        Failure(MaterialFolderErrors.TargetNotFoundCode, MaterialFolderErrors.TargetNotFoundMessage);

    private static MaterialResult<Unit> Cancelled() => Failure("zahtev.otkazan", "Zahtev je otkazan.");

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}
