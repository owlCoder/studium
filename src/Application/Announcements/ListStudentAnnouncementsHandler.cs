using Application.Enrollments;
using Domain.Announcements;

namespace Application.Announcements;

/// <summary>US-8.6: objavljena obaveštenja izvođenja na kojima student ima aktivno članstvo, najnovija prvo.</summary>
public sealed class ListStudentAnnouncementsHandler
{
    private readonly IStudentOfferingsReader _offerings;
    private readonly IAnnouncementRepository _announcements;

    public ListStudentAnnouncementsHandler(IStudentOfferingsReader offerings, IAnnouncementRepository announcements)
    {
        _offerings = offerings;
        _announcements = announcements;
    }

    public async Task<IReadOnlyList<StudentAnnouncementDto>> HandleAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var result = new List<StudentAnnouncementDto>();
        foreach (var offering in await _offerings.ListActiveForStudentAsync(studentId, cancellationToken))
        {
            var rows = await _announcements.ListByOfferingAsync(offering.OfferingId, cancellationToken);
            result.AddRange(rows
                .Where(a => a.State == AnnouncementState.Published)
                .Select(a => new StudentAnnouncementDto(a.Id, a.OfferingId, a.Title, a.Body, a.PublishedAt)));
        }

        return result.OrderByDescending(a => a.PublishedAt).ToArray();
    }
}
