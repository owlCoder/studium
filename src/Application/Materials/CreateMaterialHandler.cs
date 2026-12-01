using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Kreira materijal u stanju nacrta (ST-009).
/// Redosled provera: prvo pravo pristupa (korisnik mora pripadati nastavnom
/// osoblju tog izvođenja, ST-005), zatim validacija podataka, pa upis.
/// Odbijen zahtev ne menja skladište.
/// </summary>
public sealed class CreateMaterialHandler
{
    private readonly IMaterialRepository _repository;
    private readonly IOfferingStaffChecker _staffChecker;

    public CreateMaterialHandler(IMaterialRepository repository, IOfferingStaffChecker staffChecker)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(staffChecker);

        _repository = repository;
        _staffChecker = staffChecker;
    }

    /// <exception cref="MaterialAccessDeniedException">
    /// Korisnik nije zadat ili ne pripada nastavnom osoblju izvođenja.
    /// </exception>
    /// <exception cref="ArgumentException">Neispravni podaci materijala (npr. prazan naziv).</exception>
    public async Task<Guid> HandleAsync(
        CreateMaterialCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var isStaff = command.RequestingUserId != Guid.Empty
            && command.CourseOfferingId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                command.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
        {
            throw new MaterialAccessDeniedException(
                "Samo nastavno osoblje izvođenja može kreirati materijal.");
        }

        var material = new Material(
            Guid.NewGuid(),
            command.CourseOfferingId,
            command.Name,
            command.Description);

        // TODO(ST-009 Result): privremeni most, ukloniti kad 7mariJa pređe na MaterialResult.
        // IMaterialRepository.AddAsync više ne baca izuzetak, nego vraća MaterialResult.
        // Most čuva staro ponašanje ovog handlera (neuspeh upisa = izuzetak kao ranije).
        // Provera „is { IsFailure: true }” umesto „.IsFailure” jer Moq bez Setup-a vraća null.
        var added = await _repository.AddAsync(material, cancellationToken);
        if (added is { IsFailure: true })
        {
            if (added.Error.Code == "zahtev.otkazan")
                throw new OperationCanceledException(added.Error.Message, cancellationToken);
            throw new InvalidOperationException(added.Error.Message);
        }

        return material.Id;
    }
}
