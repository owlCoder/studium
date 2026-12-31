using Application.Materials;
using Domain.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Memorijski adapter za fascikle materijala (ST-010); nema trajnog čuvanja podataka.
/// Služi do uvođenja baze (zahteva ADR, videti docs/architecture.md).
/// Jedinstvenost naziva i mesta na istom nivou i postojanje nadređene fascikle proveravaju se pod
/// istim zaključavanjem kao izmena, što bi u bazi radili <c>UNIQUE</c> ograničenja i strani ključ.
/// Greške vraća kao <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class InMemoryMaterialFolderRepository : IMaterialFolderRepository
{
    private readonly object _lock = new();
    private readonly Dictionary<Guid, MaterialFolder> _folders = new();

    public Task<MaterialResult<Unit>> AddAsync(MaterialFolder folder, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Failure("zahtev.otkazan", "Zahtev je otkazan."));

        lock (_lock)
        {
            if (_folders.ContainsKey(folder.Id))
            {
                return Task.FromResult(Failure(
                    "fascikla.duplikat",
                    $"Fascikla sa identifikatorom '{folder.Id}' već postoji."));
            }

            // Nadređena fascikla je mogla biti uklonjena posle provere u slučaju upotrebe.
            if (folder.ParentFolderId != MaterialFolder.RootId && !_folders.ContainsKey(folder.ParentFolderId))
            {
                return Task.FromResult(Failure(
                    MaterialFolderErrors.ParentNotFoundCode,
                    MaterialFolderErrors.ParentNotFoundMessage));
            }

            var siblings = OnLevel(folder.CourseOfferingId, folder.ParentFolderId);

            if (siblings.Any(f => f.HasName(folder.Name)))
            {
                return Task.FromResult(Failure(
                    "fascikla.naziv_zauzet",
                    "Fascikla sa tim nazivom već postoji na ovom nivou."));
            }

            if (siblings.Any(f => f.SortOrder == folder.SortOrder))
            {
                return Task.FromResult(Failure(
                    "fascikla.redosled_zauzet",
                    "Redosled fascikli je u međuvremenu promenjen. Pokušajte ponovo."));
            }

            _folders.Add(folder.Id, folder);
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    public Task<MaterialResult<MaterialFolder>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(FolderFailure("zahtev.otkazan", "Zahtev je otkazan."));

        lock (_lock)
        {
            return Task.FromResult(_folders.TryGetValue(id, out var folder)
                ? MaterialResult<MaterialFolder>.Success(folder)
                : FolderFailure("fascikla.nije_pronadjena", "Fascikla ne postoji."));
        }
    }

    public Task<MaterialResult<MaterialFolder>> RenameAsync(
        Guid id,
        string newName,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(FolderFailure("zahtev.otkazan", "Zahtev je otkazan."));

        lock (_lock)
        {
            if (!_folders.TryGetValue(id, out var folder))
                return Task.FromResult(FolderFailure("fascikla.nije_pronadjena", "Fascikla ne postoji."));

            // Sama fascikla se preskače: promena velikih i malih slova nije sukob sa samom sobom.
            var nameTaken = OnLevel(folder.CourseOfferingId, folder.ParentFolderId)
                .Any(f => f.Id != id && f.HasName(newName));
            if (nameTaken)
            {
                return Task.FromResult(FolderFailure(
                    "fascikla.naziv_zauzet",
                    "Fascikla sa tim nazivom već postoji na ovom nivou."));
            }

            var renamed = folder.Renamed(newName);
            _folders[id] = renamed;
            return Task.FromResult(MaterialResult<MaterialFolder>.Success(renamed));
        }
    }

    public Task<MaterialResult<Unit>> ReorderAsync(
        Guid id,
        ReorderDirection direction,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Failure("zahtev.otkazan", "Zahtev je otkazan."));

        lock (_lock)
        {
            if (!_folders.TryGetValue(id, out var folder))
                return Task.FromResult(Failure("fascikla.nije_pronadjena", "Fascikla ne postoji."));

            var level = OnLevel(folder.CourseOfferingId, folder.ParentFolderId)
                .OrderBy(f => f.SortOrder)
                .ToArray();
            var index = Array.FindIndex(level, f => f.Id == id);
            var neighborIndex = direction == ReorderDirection.Up ? index - 1 : index + 1;

            if (neighborIndex < 0 || neighborIndex >= level.Length)
            {
                return Task.FromResult(Failure(
                    "fascikla.na_granici_nivoa",
                    direction == ReorderDirection.Up
                        ? "Fascikla je već prva na svom nivou."
                        : "Fascikla je već poslednja na svom nivou."));
            }

            // Menjaju se samo dva mesta, pa rupe u brojevima (posle uklanjanja) ne smetaju.
            var neighbor = level[neighborIndex];
            _folders[folder.Id] = folder.Reordered(neighbor.SortOrder);
            _folders[neighbor.Id] = neighbor.Reordered(folder.SortOrder);
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    public Task<MaterialResult<Unit>> MoveAsync(
        Guid id,
        Guid targetFolderId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Failure("zahtev.otkazan", "Zahtev je otkazan."));

        lock (_lock)
        {
            if (!_folders.TryGetValue(id, out var folder))
                return Task.FromResult(Failure("fascikla.nije_pronadjena", "Fascikla ne postoji."));

            // Ista greška za nepostojeću fasciklu i fasciklu drugog izvođenja, da odgovor
            // ne otkriva da fascikla postoji na drugom izvođenju.
            var targetExists = targetFolderId == MaterialFolder.RootId
                || (_folders.TryGetValue(targetFolderId, out var target)
                    && target.CourseOfferingId == folder.CourseOfferingId);
            if (!targetExists)
                return Task.FromResult(Failure("fascikla.nije_pronadjena", "Odredišna fascikla ne postoji."));

            if (MaterialFolderHierarchy.IsSelfOrDescendant(_folders.Values, id, targetFolderId))
            {
                return Task.FromResult(Failure(
                    "fascikla.ciklus",
                    "Fascikla ne može da se premesti u samu sebe ni u svoju podfasciklu."));
            }

            // Fascikla je već na tom nivou, pa zadržava svoje mesto.
            if (folder.ParentFolderId == targetFolderId)
                return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));

            var level = OnLevel(folder.CourseOfferingId, targetFolderId);
            if (level.Any(f => f.HasName(folder.Name)))
            {
                return Task.FromResult(Failure(
                    "fascikla.naziv_zauzet",
                    "Fascikla sa tim nazivom već postoji na ovom nivou."));
            }

            // Najveći + 1, a ne broj fascikli: posle uklanjanja ostaju rupe u brojevima.
            var lastPlace = level.Length == 0 ? 0 : level.Max(f => f.SortOrder) + 1;
            _folders[id] = folder.MovedTo(targetFolderId, lastPlace);
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    public Task<MaterialResult<Unit>> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Failure("zahtev.otkazan", "Zahtev je otkazan."));

        lock (_lock)
        {
            if (!_folders.ContainsKey(id))
                return Task.FromResult(Failure("fascikla.nije_pronadjena", "Fascikla ne postoji."));

            if (_folders.Values.Any(f => f.ParentFolderId == id))
            {
                return Task.FromResult(Failure(
                    MaterialFolderErrors.NotEmptyCode,
                    MaterialFolderErrors.NotEmptyMessage));
            }

            _folders.Remove(id);
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    public Task<MaterialResult<IReadOnlyList<MaterialFolder>>> ListByParentAsync(
        Guid courseOfferingId,
        Guid parentFolderId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(CancelledList());

        lock (_lock)
        {
            return Task.FromResult(MaterialResult<IReadOnlyList<MaterialFolder>>.Success(
                OnLevel(courseOfferingId, parentFolderId)));
        }
    }

    public Task<MaterialResult<IReadOnlyList<MaterialFolder>>> ListByOfferingAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(CancelledList());

        lock (_lock)
        {
            return Task.FromResult(MaterialResult<IReadOnlyList<MaterialFolder>>.Success(
                _folders.Values.Where(f => f.CourseOfferingId == courseOfferingId).ToArray()));
        }
    }

    // Poziva se samo unutar zaključavanja; vraća kopiju, pa se lista posle ne menja.
    private MaterialFolder[] OnLevel(Guid courseOfferingId, Guid parentFolderId) =>
        _folders.Values
            .Where(f => f.CourseOfferingId == courseOfferingId && f.ParentFolderId == parentFolderId)
            .ToArray();

    private static MaterialResult<IReadOnlyList<MaterialFolder>> CancelledList() =>
        MaterialResult<IReadOnlyList<MaterialFolder>>.Failure(
            "zahtev.otkazan", "Zahtev je otkazan.", Array.Empty<MaterialFolder>());

    private static MaterialResult<MaterialFolder> FolderFailure(string code, string message) =>
        MaterialResult<MaterialFolder>.Failure(code, message, new MaterialFolder());

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}
