using Application.Engagements;
using Domain.Common;
using Domain.Staff;

namespace Application.Announcements;


public sealed class StaffAnnouncementAccess : IAnnouncementAccess
{
    private readonly IStaffOfferingsReader _staffOfferings;
    private readonly IPublishRightReader _publishRights;

    public StaffAnnouncementAccess(IStaffOfferingsReader staffOfferings, IPublishRightReader publishRights)
    {
        _staffOfferings = staffOfferings;
        _publishRights = publishRights;
    }

    public async Task<Result> CanWriteAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        var role = await RoleOnOfferingAsync(userId, offeringId, cancellationToken);
        if (role == Responsibility.Unknown)
        {
            return Result.Failure(AnnouncementAccessErrorCodes.AccessDenied);
        }

        return Result.Success();
    }

    public async Task<Result> CanPublishAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        var role = await RoleOnOfferingAsync(userId, offeringId, cancellationToken);
        if (role == Responsibility.ResponsibleTeacher || role == Responsibility.Teacher)
        {
            return Result.Success();
        }

        if (role == Responsibility.Assistant && await _publishRights.HasPublishRightAsync(userId, offeringId, cancellationToken))
        {
            return Result.Success();
        }

        return Result.Failure(AnnouncementAccessErrorCodes.AccessDenied);
    }

    private async Task<Responsibility> RoleOnOfferingAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken)
    {
        var offerings = await _staffOfferings.ListActiveForUserAsync(userId, cancellationToken);
        var matches = offerings.Where(offering => offering.OfferingId == offeringId).ToArray();
        if (matches.Length == 0)
        {
            return Responsibility.Unknown;
        }

        return matches[0].Role;
    }
}
