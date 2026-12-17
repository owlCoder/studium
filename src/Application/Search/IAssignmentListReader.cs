using Domain.Assignments;

namespace Application.Search;

/// <summary>
/// Čita sve zadatke (ST-011) za potrebe pretrage (ST-018, KT2 US-13).
/// Poseban mali interfejs da pretraga ne zavisi od čuvanja zadataka (ISP).
/// Ne baca izuzetke: bez zadataka vraća praznu listu.
/// </summary>
public interface IAssignmentListReader
{
    Task<IReadOnlyList<Assignment>> ListAsync(CancellationToken cancellationToken = default);
}
