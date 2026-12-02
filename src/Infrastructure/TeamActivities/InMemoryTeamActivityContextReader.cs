using Application.TeamActivities;
using Application.Common;
using Application.Courses;
using Domain.Courses;

namespace Infrastructure.TeamActivities;

/// <summary>
/// Privremena implementacija porta <see cref="ITeamActivityContextReader"/>: oznaka
/// oblika <c>OZNAKA-xxxxx</c> razrešava se na kataloški predmet preko
/// <see cref="ICourseReader"/>. Kada ST-004 uvede izvođenja predmeta, ovaj adapter
/// se zamenjuje implementacijom koja razrešava oznaku izvođenja; domen, port
/// repozitorijuma i slučajevi upotrebe ostaju nepromenjeni.
/// Neuspesi se vraćaju kao status, bez izuzetaka.
/// </summary>
public sealed class InMemoryTeamActivityContextReader : ITeamActivityContextReader
{
    private readonly ICourseReader _courseReader;

    public InMemoryTeamActivityContextReader(ICourseReader courseReader)
    {
        _courseReader = courseReader;
    }

    public async Task<TeamActivityContextLookup> ResolveAsync(
        string? contextSlug,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return TeamActivityContextLookup.Canceled();
        }

        try
        {
            var courses = await _courseReader.ListAsync(cancellationToken);
            var matches = courses
                .Where(course => EntitySlug.Matches(contextSlug, course.Code, course.Id))
                .ToList();

            return matches.Count switch
            {
                0 => TeamActivityContextLookup.NotFound(
                    $"Kontekst \"{contextSlug}\" nije pronađen."),
                > 1 => TeamActivityContextLookup.Ambiguous(
                    $"Oznaka \"{contextSlug}\" nije jedinstvena."),
                _ => TeamActivityContextLookup.Found(ToContext(matches[0]))
            };
        }
        catch (OperationCanceledException)
        {
            return TeamActivityContextLookup.Canceled();
        }
    }

    private static TeamActivityContext ToContext(Course course) =>
        new(course.Id);
}
