using Application.Search;
using Domain.Assignments;

namespace Infrastructure.Search;

/// <summary>
/// Memorijska lista zadataka za pretragu (ST-018, KT2 US-13); nema trajnog čuvanja.
/// Ne baca izuzetke: bez podataka je prazna, a prazne (null) stavke preskače.
/// </summary>
public sealed class InMemoryAssignmentListReader : IAssignmentListReader
{
    private readonly IReadOnlyList<Assignment> _assignments;

    public InMemoryAssignmentListReader(IEnumerable<Assignment?>? assignments)
    {
        _assignments = (assignments ?? Array.Empty<Assignment?>())
            .OfType<Assignment>()
            .ToArray();
    }

    public Task<IReadOnlyList<Assignment>> ListAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_assignments);
    }
}
