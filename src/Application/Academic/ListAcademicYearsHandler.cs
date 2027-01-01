using Application.Access;
using Domain.Academic;
using Domain.Common;

namespace Application.Academic;

/// <summary>
/// Pregled i pretraga akademskih godina (ST-004). Sme samo prijavljen administrator.
/// Greške idu kroz Result, a lista je uvek prazna (nikad null) kad nema rezultata.
/// </summary>
public sealed class ListAcademicYearsHandler
{
    private readonly IAcademicYearRepository _repository;

    public ListAcademicYearsHandler(IAcademicYearRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<AcademicYear>>> HandleAsync(
        UserContext requestedBy,
        string query = "",
        CancellationToken cancellationToken = default)
    {
        var empty = Array.Empty<AcademicYear>();

        if (requestedBy is null || !requestedBy.IsValid)
        {
            return Result<IReadOnlyList<AcademicYear>>.Failure("Korisnik nije prijavljen.", empty);
        }

        if (requestedBy.Role != UserRole.Administrator)
        {
            return Result<IReadOnlyList<AcademicYear>>.Failure(
                "Samo administrator može pregledati akademske godine.", empty);
        }

        var all = await _repository.ListAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(query))
        {
            return Result<IReadOnlyList<AcademicYear>>.Success(all);
        }

        var normalized = query.Trim();

        IReadOnlyList<AcademicYear> found = all
            .Where(y => y.Label.Contains(normalized, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Result<IReadOnlyList<AcademicYear>>.Success(found);
    }
}
