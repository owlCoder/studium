using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Activities;
using Domain.Common;
using Domain.Dashboard;

namespace Application.Activities;

/// <summary>
/// US-7.3: prava implementacija <see cref="IOpenActivityCounter"/>.
/// Svaki poziv ponovo čita aktivnosti, predaje i pojedinačne rokove i primenjuje <see cref="OpenActivityRule"/>,
/// a koje se vrste broje odlučuje Milenin registar (US-7.6);
/// ništa ne kešira, pa broj na početnoj strani prati stvarno stanje.
/// US-7.9: ako student ima pojedinačni rok (ST-015), on važi umesto zajedničkog.
/// Očekivani neuspeh vraća kao Result sa kodom, bez izuzetaka.
/// </summary>
public sealed class OpenActivityCounter : IOpenActivityCounter
{
    private readonly IActivityReader _activities;
    private readonly IActivitySubmissionReader _submissions;
    private readonly IIndividualDeadlineReader _individualDeadlines;
    private readonly OpenActivityRule _rule;
    private readonly TimeProvider _time;

    /// <summary>US-7.3: bez pojedinačnih rokova (važi samo zajednički rok).</summary>
    public OpenActivityCounter(IActivityReader activities, IActivitySubmissionReader submissions, FeatureRegistry registry, TimeProvider time)
        : this(activities, submissions, NoIndividualDeadlines.Instance, registry, time)
    {
    }

    /// <summary>US-7.9: sa pojedinačnim rokovima studenta (ST-015).</summary>
    public OpenActivityCounter(IActivityReader activities, IActivitySubmissionReader submissions, IIndividualDeadlineReader individualDeadlines, FeatureRegistry registry, TimeProvider time)
    {
        _activities = activities;
        _submissions = submissions;
        _individualDeadlines = individualDeadlines;
        _rule = new OpenActivityRule(registry);
        _time = time;
    }

    public async Task<Result<int>> CountOpenAsync(Guid studentId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        if (studentId == Guid.Empty)
        {
            return Result<int>.Failure(OpenActivityErrorCodes.StudentRequired, 0);
        }
        if (offeringId == Guid.Empty)
        {
            return Result<int>.Failure(OpenActivityErrorCodes.OfferingRequired, 0);
        }
        if (cancellationToken.IsCancellationRequested)
        {
            return Result<int>.Failure(OpenActivityErrorCodes.RequestCancelled, 0);
        }

        var activities = await _activities.ListForOfferingAsync(offeringId, cancellationToken);
        var submissions = await _submissions.ListForStudentAsync(studentId, offeringId, cancellationToken);
        var deadlines = await _individualDeadlines.ListIndividualDeadlinesAsync(studentId, offeringId, cancellationToken);

        var ofOffering = activities.Where(a => a.OfferingId == offeringId);
        var count = _rule.CountOpen(ofOffering, studentId, submissions, deadlines, _time.GetUtcNow());

        return Result<int>.Success(count);
    }

    /// <summary>Izvor bez pojedinačnih rokova: važi samo zajednički rok.</summary>
    private sealed class NoIndividualDeadlines : IIndividualDeadlineReader
    {
        public static readonly NoIndividualDeadlines Instance = new();

        public Task<IReadOnlyList<IndividualDeadline>> ListIndividualDeadlinesAsync(Guid studentId, Guid offeringId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<IndividualDeadline>>(Array.Empty<IndividualDeadline>());
    }
}
