using Application.Access;
using Domain.Academic;
using Domain.Common;

namespace Application.Academic;

public sealed class UpdateAcademicYearHandler
{
    private readonly IAcademicYearRepository _repository;

    public UpdateAcademicYearHandler(IAcademicYearRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> HandleAsync(
        UserContext user,
        UpdateAcademicYearCommand command,
        CancellationToken cancellationToken = default)
    {
        // Provera uloge ide prva, pre bilo kakve validacije ili čitanja podataka.
        if (!AdminGuard.CanManage(user))
        {
            return Result.Failure(AdminGuard.DeniedMessage);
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
