using Application.Enrollments;
using Domain.Announcements;
using Domain.Common;

namespace Application.Announcements;

public sealed class GetAnnouncementHandler
{
    private readonly IAnnouncementRepository _announcements;
    private readonly IStudentOfferingsReader _studentOfferings;
    private readonly IAnnouncementAccess _access;

    public GetAnnouncementHandler(IAnnouncementRepository announcements, IStudentOfferingsReader studentOfferings, IAnnouncementAccess access)
    {
        _announcements = announcements;
        _studentOfferings = studentOfferings;
        _access = access;
    }

    public async Task<Result<AnnouncementDetailsDto>> HandleAsync(Guid userId, Guid announcementId, CancellationToken cancellationToken = default)
    {
        var announcement = await _announcements.FindByIdAsync(announcementId, cancellationToken);
        if (announcement.Id == Guid.Empty || announcement.State == AnnouncementState.Withdrawn)
        {
            return NotFound();
        }

        if (announcement.State == AnnouncementState.Published
            && await IsActiveStudentAsync(userId, announcement.OfferingId, cancellationToken))
        {
            return Result<AnnouncementDetailsDto>.Success(ToDto(announcement));
        }

        var staff = await _access.CanWriteAsync(userId, announcement.OfferingId, cancellationToken);
        return staff.IsSuccess ? Result<AnnouncementDetailsDto>.Success(ToDto(announcement)) : NotFound();
    }

    private async Task<bool> IsActiveStudentAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken)
    {
        var offerings = await _studentOfferings.ListActiveForStudentAsync(userId, cancellationToken);
        return offerings.Any(offering => offering.OfferingId == offeringId);
    }

    private static Result<AnnouncementDetailsDto> NotFound()
    {
        return Result<AnnouncementDetailsDto>.Failure(AnnouncementRepositoryErrorCodes.NotFound, AnnouncementDetailsDto.Empty);
    }

    private static AnnouncementDetailsDto ToDto(Announcement announcement)
    {
        return new AnnouncementDetailsDto(announcement.Id, announcement.OfferingId, announcement.Title, announcement.Body, AnnouncementStateLabels.For(announcement.State), announcement.PublishedAt);
    }
}

