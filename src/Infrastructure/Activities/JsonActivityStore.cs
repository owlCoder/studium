using Application.Activities;
using Domain.Activities;
using Domain.Common;

namespace Infrastructure.Activities;

/// <summary>
/// US-7.3, US-7.9: trajni adapter za sva tri porta brojača otvorenih aktivnosti.
/// Podaci su u JSON fajlu (<see cref="ActivitiesJsonFile"/>); fajl se čita pri svakom zahtevu, pa nema keša.
/// Ispravnost ulaza proveravaju domenski modeli (Validate); neispravan zapis se ne upisuje,
/// a neispravan red iz fajla se preskače. Bez izuzetaka i null vrednosti.
/// </summary>
public sealed class JsonActivityStore : IActivityReader, IActivitySubmissionReader, IIndividualDeadlineReader
{
    private readonly object _lock = new();
    private readonly string _path;

    public JsonActivityStore(string path)
    {
        _path = path;
    }

    public Result AddActivity(Activity activity)
    {
        var valid = activity.Validate();
        if (!valid.IsSuccess)
        {
            return valid;
        }

        lock (_lock)
        {
            var loaded = ActivitiesJsonFile.Load(_path);
            if (!loaded.CanWrite)
            {
                return Result.Failure(OpenActivityErrorCodes.StorageUnavailable);
            }
            var content = loaded.Content;
            content.Activities.Add(ActivitiesJsonFile.ToRow(activity));
            ActivitiesJsonFile.Write(_path, content);
        }
        return Result.Success();
    }

    public Result AddSubmission(ActivitySubmission submission)
    {
        var valid = submission.Validate();
        if (!valid.IsSuccess)
        {
            return valid;
        }

        lock (_lock)
        {
            var loaded = ActivitiesJsonFile.Load(_path);
            if (!loaded.CanWrite)
            {
                return Result.Failure(OpenActivityErrorCodes.StorageUnavailable);
            }
            var content = loaded.Content;
            if (content.Activities.All(a => a.Id != submission.ActivityId))
            {
                return Result.Failure(OpenActivityErrorCodes.ActivityNotFound);
            }
            content.Submissions.Add(ActivitiesJsonFile.ToRow(submission));
            ActivitiesJsonFile.Write(_path, content);
        }
        return Result.Success();
    }

    /// <summary>US-7.9: postavlja (ili menja) pojedinačni rok; raniji rok istog studenta za istu aktivnost se zamenjuje.</summary>
    public Result SetIndividualDeadline(IndividualDeadline deadline)
    {
        var valid = deadline.Validate();
        if (!valid.IsSuccess)
        {
            return valid;
        }

        lock (_lock)
        {
            var loaded = ActivitiesJsonFile.Load(_path);
            if (!loaded.CanWrite)
            {
                return Result.Failure(OpenActivityErrorCodes.StorageUnavailable);
            }
            var content = loaded.Content;
            if (content.Activities.All(a => a.Id != deadline.ActivityId))
            {
                return Result.Failure(OpenActivityErrorCodes.ActivityNotFound);
            }
            content.IndividualDeadlines.RemoveAll(d => d.ActivityId == deadline.ActivityId && d.StudentId == deadline.StudentId);
            content.IndividualDeadlines.Add(ActivitiesJsonFile.ToRow(deadline));
            ActivitiesJsonFile.Write(_path, content);
        }
        return Result.Success();
    }

    public Task<IReadOnlyList<Activity>> ListForOfferingAsync(Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<Activity> result = ActivitiesOf(ActivitiesJsonFile.Load(_path).Content, offeringId);
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<ActivitySubmission>> ListForStudentAsync(Guid studentId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var content = ActivitiesJsonFile.Load(_path).Content;
            var activityIds = ActivitiesOf(content, offeringId).Select(a => a.Id).ToHashSet();

            IReadOnlyList<ActivitySubmission> result = content.Submissions
                .Select(ActivitiesJsonFile.ToSubmission)
                .Where(s => s.Validate().IsSuccess && s.StudentId == studentId && activityIds.Contains(s.ActivityId))
                .ToArray();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<IndividualDeadline>> ListIndividualDeadlinesAsync(Guid studentId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var content = ActivitiesJsonFile.Load(_path).Content;
            var activityIds = ActivitiesOf(content, offeringId).Select(a => a.Id).ToHashSet();

            IReadOnlyList<IndividualDeadline> result = content.IndividualDeadlines
                .Select(ActivitiesJsonFile.ToIndividualDeadline)
                .Where(d => d.Validate().IsSuccess && d.StudentId == studentId && activityIds.Contains(d.ActivityId))
                .ToArray();
            return Task.FromResult(result);
        }
    }

    private static Activity[] ActivitiesOf(ActivitiesJsonFile.Content content, Guid offeringId) =>
        content.Activities
            .Select(ActivitiesJsonFile.ToActivity)
            .Where(a => a.Validate().IsSuccess && a.OfferingId == offeringId)
            .ToArray();
}
