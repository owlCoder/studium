using Domain.Academic;
using Domain.Common;
using Application.Access;

namespace Application.Academic;

public sealed class CreateAcademicYearHandler
{
    private readonly IAcademicYearRepository _repository;

    public CreateAcademicYearHandler(IAcademicYearRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> HandleAsync(
        CreateAcademicYearCommand command,
        CancellationToken cancellationToken = default)
    {
        
        if (command.RequestedBy is null || !command.RequestedBy.IsValid)
        {
            return Result<Guid>.Failure("Korisnik nije prijavljen.");
        }

        if (command.RequestedBy.Role != UserRole.Administrator)
        {
            return Result<Guid>.Failure("Samo administrator može otvoriti akademsku godinu.");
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
