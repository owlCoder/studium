
using Domain.Academic;
using Domain.Common;
using Application.Access;   

namespace Application.Academic;

public sealed class UpdateAcademicYearHandler
{
    private readonly IAcademicYearRepository _repository;

    public UpdateAcademicYearHandler(IAcademicYearRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> HandleAsync(
        UpdateAcademicYearCommand command,
        CancellationToken cancellationToken = default)
    {
        
        if (command.RequestedBy is null || !command.RequestedBy.IsValid)
        {
            return Result.Failure("Korisnik nije prijavljen.");
        }

        if (command.RequestedBy.Role != UserRole.Administrator)
        {
            return Result.Failure("Samo administrator može izmeniti akademsku godinu.");
        }
        var existing = await _repository.GetByIdAsync(
            command.Id, cancellationToken);

        if (existing is null)
        {
            return Result.Failure("Akademska godina ne postoji.");
        }

        var updated = AcademicYear.Create(
            existing.Id,
            command.Label,
            command.StartsAt,
            command.EndsAt);

        if (updated.IsFailure)
        {
            return Result.Failure(updated.Error);
        }

        if (!await _repository.TryUpdateAsync(
            updated.Value!, cancellationToken))
        {
            return Result.Failure(
                $"Akademska godina '{updated.Value!.Label}' već postoji ili nije moguće izvršiti izmenu.");
        }

        return Result.Success();
    }
}
