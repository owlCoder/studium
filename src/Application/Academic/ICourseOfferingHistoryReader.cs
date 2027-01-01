using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// ST-004: sva izvođenja jednog predmeta kroz akademske godine.
/// Nikad ne vraća null i ne baca izuzetak: predmet bez izvođenja daje praznu listu.
/// </summary>
public interface ICourseOfferingHistoryReader
{
    /// <summary>
    /// Vraća sva izvođenja predmeta, uključujući arhivirana. Ako ih nema, vraća praznu listu.
    /// </summary>
    Task<IReadOnlyList<CourseOffering>> ListByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);
}
