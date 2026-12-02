namespace Application.TeamActivities;

/// <summary>
/// Vraća sve aktivnosti, bez filtriranja po predmetu; filtriranje i autorizacija
/// nisu deo ovog demonstracionog toka. Otkazivanje se vraća kao status,
/// bez bacanja izuzetka.
/// </summary>
public sealed class ListTeamActivitiesHandler
{
    private readonly ITeamActivityRepository _repository;

    public ListTeamActivitiesHandler(ITeamActivityRepository repository)
    {
        _repository = repository;
    }

    public async Task<ListTeamActivitiesResult> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        var outcome = await _repository.ListAsync(cancellationToken);

        if (!outcome.IsSuccess)
        {
            return ListTeamActivitiesResult.Canceled();
        }

        var activities = outcome.Activities
            .OrderBy(activity => activity.StartDate)
            .ThenBy(activity => activity.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(activity => activity.Id)
            .Select(TeamActivityListItem.From)
            .ToArray();

        return ListTeamActivitiesResult.Success(activities);
    }
}
