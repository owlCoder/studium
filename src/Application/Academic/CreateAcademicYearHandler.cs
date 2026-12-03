using Application.Access;
using Domain.Academic;
using Domain.Common;

namespace Application.Academic;

public sealed class CreateAcademicYearHandler
{
    private readonly IAcademicYearRepository _repository;

    public CreateAcademicYearHandler(IAcademicYearRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> HandleAsync(
        UserContext user,
        CreateAcademicYearCommand command,
        CancellationToken cancellationToken = default)
    {
        // Provera uloge ide prva, pre bilo kakve validacije ili čitanja podataka.
        if (!AdminGuard.CanManage(user))
        {
            return Result<Guid>.Failure(AdminGuard.DeniedMessage);
        }

        var created = AcademicYear.Create(
            Guid.NewGuid(),
            command.Label,
            command.StartsAt,
            command.EndsAt);

        if (created.IsFailure)
        {
            return Result<Guid>.Failure(created.Error);
        }

        var year = created.Value!;

        if (!await _repository.TryAddAsync(year, cancellationToken))
        {
            return Result<Guid>.Failure(
                $"Akademska godina '{year.Label}' već postoji.");
        }

        return Result<Guid>.Success(year.Id);
    }
}
