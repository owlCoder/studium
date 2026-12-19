using Application.Activities;
using Application.Engagements;
using Domain.Activities;
using Domain.Common;
using Domain.Dashboard;

namespace Application.Home;


public sealed class CheckContentAccessHandler
{
    private readonly IMyOfferingsQuery _myOfferings;
    private readonly IActivityReader _activities;
    private readonly IIndividualDeadlineReader _individualDeadlines;
    private readonly FeatureRegistry _registry;

    public CheckContentAccessHandler(
         IMyOfferingsQuery myOfferings,
        IActivityReader activities,
        IIndividualDeadlineReader individualDeadlines,
        FeatureRegistry registry)
    {
        _myOfferings = myOfferings;
        _activities = activities;
        _individualDeadlines = individualDeadlines;
        _registry = registry;
    }

    public async Task<Result<OfferingAccessDto>> ForOfferingAsync(
     Guid userId,
     Guid offeringId,
     CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return NoOffering(HomeErrorCodes.UserRequired);
        }
        if (offeringId == Guid.Empty)
        {
            return NoOffering(HomeErrorCodes.OfferingRequired);
        }

        var offerings = await _myOfferings.HandleAsync(userId, cancellationToken);
        if (!offerings.IsSuccess)
        {
            return NoOffering(offerings.Error);
        }

        var mine = offerings.Value is MyOfferingsDto value ? value : new MyOfferingsDto();
        var teaching = mine.Teaching.Where(row => row.OfferingId == offeringId).ToArray();
        if (teaching.Length > 0)
        {
            var taught = teaching[0];
            return Result<OfferingAccessDto>.Success(
                new OfferingAccessDto(taught.OfferingId, taught.CourseName, taught.AcademicYear, taught.RoleName));
        }

        var enrolled = mine.Enrolled.Where(row => row.OfferingId == offeringId).ToArray();
        if (enrolled.Length == 0)
        {
            return NoOffering(HomeErrorCodes.ContentNotFound);
        }

        return Result<OfferingAccessDto>.Success(
                    new OfferingAccessDto(enrolled[0].OfferingId, enrolled[0].CourseName, enrolled[0].AcademicYear, string.Empty));
    }

    public async Task<Result<AssignmentAccessDto>> ForAssignmentAsync(
        Guid userId,
        Guid offeringId,
        Guid activityId,
        CancellationToken cancellationToken = default)
    {
        if (activityId == Guid.Empty)
        {
            return NoAssignment(HomeErrorCodes.ActivityRequired);
        }

        var offering = await ForOfferingAsync(userId, offeringId, cancellationToken);
        if (!offering.IsSuccess)
        {
            return NoAssignment(offering.Error);
        }

        var activities = await _activities.ListForOfferingAsync(offeringId, cancellationToken);
        var matches = activities.Where(a => a.Id == activityId && a.OfferingId == offeringId).ToArray();
        if (matches.Length == 0 || !_registry.IsActivitySupported(matches[0].ActivityType))
        {
            return NoAssignment(HomeErrorCodes.ContentNotFound);
        }

        var activity = matches[0];

        var isStaff = offering.Value is OfferingAccessDto access && access.Role.Length > 0;
        if (isStaff)
        {
            return Result<AssignmentAccessDto>.Success(
                new AssignmentAccessDto(activity.Id, offeringId, activity.ActivityType, activity.IsPublished, activity.Deadline));
        }

        if (!activity.IsPublished)
        {
            return NoAssignment(HomeErrorCodes.ContentNotFound);
        }

        var deadlines = await _individualDeadlines.ListIndividualDeadlinesAsync(userId, offeringId, cancellationToken);
        return Result<AssignmentAccessDto>.Success(new AssignmentAccessDto(
            activity.Id,
            offeringId,
            activity.ActivityType,
            isPublished: true,
            OpenActivityRule.EffectiveDeadline(activity, userId, deadlines)));
    }

    public async Task<Result<AreaAccessDto>> ForAreaAsync(
        Guid userId,
        Guid offeringId,
        string area,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(area)
            || !area.All(char.IsLetter)
            || !Enum.TryParse<FunctionalArea>(area, ignoreCase: true, out var functionalArea)
            || !_registry.IsAreaAvailable(functionalArea))
        {
            return NoArea(HomeErrorCodes.ContentNotFound);
        }

        var offering = await ForOfferingAsync(userId, offeringId, cancellationToken);
        if (!offering.IsSuccess)
        {
            return NoArea(offering.Error);
        }

        var found = offering.Value is OfferingAccessDto access ? access : new OfferingAccessDto();
        return Result<AreaAccessDto>.Success(new AreaAccessDto(
            found.OfferingId,
            found.CourseName,
            found.AcademicYear,
            functionalArea.ToString().ToLowerInvariant()));
    }

    // Neuspjeh nosi prazan objekat umjesto null, a kod kaže zašto sadržaj nije otvoren.
    private static Result<OfferingAccessDto> NoOffering(string error) =>
        Result<OfferingAccessDto>.Failure(error, new OfferingAccessDto());

    private static Result<AssignmentAccessDto> NoAssignment(string error) =>
        Result<AssignmentAccessDto>.Failure(error, new AssignmentAccessDto());

    private static Result<AreaAccessDto> NoArea(string error) =>
        Result<AreaAccessDto>.Failure(error, new AreaAccessDto());
}
