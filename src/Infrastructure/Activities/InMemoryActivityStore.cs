using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Application.Activities;
using Domain.Activities;
using Domain.Common;

namespace Infrastructure.Activities;

/// <summary>
/// Memorijski adapter za US-7.3 dok moduli zadataka (ST-011) i predaja (ST-012) ne ponude svoje portove.
/// Implementira sva tri porta iz jednog skladišta, pa se predaja dodata preko <see cref="AddSubmission"/>
/// odmah vidi u sledećem brojanju.
/// Ovo je jedini ulaz za aktivnosti, predaje i pojedinačne rokove, pa ovde važe i provere ulaza;
/// neispravan ulaz se ne upisuje i vraća se kao Result sa kodom iz <see cref="OpenActivityErrorCodes"/>.
/// Čitanje iz memorije je trenutno, pa se otkazivanje ne proverava.
/// </summary>
public sealed class InMemoryActivityStore : IActivityReader, IActivitySubmissionReader, IIndividualDeadlineReader
{
    private readonly object _lock = new();
    private readonly List<Activity> _activities = new();
    private readonly List<ActivitySubmission> _submissions = new();
    private readonly List<IndividualDeadline> _individualDeadlines = new();

    public Result AddActivity(Activity activity)
    {
        if (activity.Id == Guid.Empty)
        {
            return Result.Failure(OpenActivityErrorCodes.ActivityRequired);
        }
        if (activity.OfferingId == Guid.Empty)
        {
            return Result.Failure(OpenActivityErrorCodes.OfferingRequired);
        }
        if (string.IsNullOrWhiteSpace(activity.ActivityType))
        {
            return Result.Failure(OpenActivityErrorCodes.ActivityTypeRequired);
        }

        lock (_lock)
        {
            _activities.Add(activity);
        }
        return Result.Success();
    }

    public Result AddSubmission(ActivitySubmission submission)
    {
        if (submission.Id == Guid.Empty)
        {
            return Result.Failure(OpenActivityErrorCodes.SubmissionRequired);
        }
        if (submission.StudentId == Guid.Empty)
        {
            return Result.Failure(OpenActivityErrorCodes.StudentRequired);
        }

        lock (_lock)
        {
            if (_activities.All(a => a.Id != submission.ActivityId))
            {
                return Result.Failure(OpenActivityErrorCodes.ActivityNotFound);
            }
            _submissions.Add(submission);
        }
        return Result.Success();
    }

    /// <summary>
    /// US-7.9: postavlja (ili menja) pojedinačni rok studenta za aktivnost.
    /// Raniji pojedinačni rok istog studenta za istu aktivnost se zamenjuje.
    /// </summary>
    public Result SetIndividualDeadline(IndividualDeadline deadline)
    {
        if (deadline.StudentId == Guid.Empty)
        {
            return Result.Failure(OpenActivityErrorCodes.StudentRequired);
        }

        lock (_lock)
        {
            if (_activities.All(a => a.Id != deadline.ActivityId))
            {
                return Result.Failure(OpenActivityErrorCodes.ActivityNotFound);
            }
            _individualDeadlines.RemoveAll(d =>
                d.ActivityId == deadline.ActivityId && d.StudentId == deadline.StudentId);
            _individualDeadlines.Add(deadline);
        }
        return Result.Success();
    }

    public Task<IReadOnlyList<Activity>> ListForOfferingAsync(Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<Activity> result = _activities
                .Where(a => a.OfferingId == offeringId)
                .ToArray();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<ActivitySubmission>> ListForStudentAsync(Guid studentId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var activityIds = ActivityIdsOf(offeringId);

            IReadOnlyList<ActivitySubmission> result = _submissions
                .Where(s => s.StudentId == studentId && activityIds.Contains(s.ActivityId))
                .ToArray();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<IndividualDeadline>> ListIndividualDeadlinesAsync(Guid studentId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var activityIds = ActivityIdsOf(offeringId);

            IReadOnlyList<IndividualDeadline> result = _individualDeadlines
                .Where(d => d.StudentId == studentId && activityIds.Contains(d.ActivityId))
                .ToArray();
            return Task.FromResult(result);
        }
    }

    // Poziva se samo unutar lock-a.
    private HashSet<Guid> ActivityIdsOf(Guid offeringId) =>
        _activities
            .Where(a => a.OfferingId == offeringId)
            .Select(a => a.Id)
            .ToHashSet();
}
