using System.Collections.Concurrent;
using Application.TeamActivities;
using Domain.TeamActivities;

namespace Infrastructure.TeamActivities;

/// <summary>
/// Memorijski adapter samo za demonstraciju; podaci se gube pri ponovnom pokretanju
/// procesa. Trajni adapter treba da implementira isti port <see cref="ITeamActivityRepository"/>.
/// Neuspesi se vraćaju kao status, bez izuzetaka.
/// </summary>
public sealed class InMemoryTeamActivityRepository : ITeamActivityRepository
{
    private readonly ConcurrentDictionary<Guid, TeamActivity> _activities = new();

    public Task<TeamActivityAddResult> AddAsync(
        TeamActivity? activity,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(TeamActivityAddResult.Canceled());
        }

        if (activity is null)
        {
            return Task.FromResult(TeamActivityAddResult.InvalidActivity());
        }

        var added = _activities.TryAdd(activity.Id, activity);

        return Task.FromResult(added
            ? TeamActivityAddResult.Added()
            : TeamActivityAddResult.DuplicateId());
    }

    public Task<TeamActivityListResult> ListAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(TeamActivityListResult.Canceled());
        }

        IReadOnlyList<TeamActivity> snapshot = _activities.Values.ToArray();

        return Task.FromResult(TeamActivityListResult.Success(snapshot));
    }
}
