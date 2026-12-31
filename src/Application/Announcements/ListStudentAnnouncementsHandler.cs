using Application.Enrollments;
using Domain.Announcements;

namespace Application.Announcements;

/// <summary>US-8.6: objavljena obaveštenja izvođenja na kojima student ima aktivno članstvo, najnovija prvo.</summary>
public sealed class ListStudentAnnouncementsHandler
{
    private readonly IStudentOfferingsReader _offerings;
    private readonly IAnnouncementRepository _announcements;

    private readonly IAnnouncementAuthorNames _authors;

    // Raniji oblik (US-8.6): bez izvora imena autora prikazuje se AnnouncementAuthor.Unknown.
    public ListStudentAnnouncementsHandler(IStudentOfferingsReader offerings, IAnnouncementRepository announcements)
        : this(offerings, announcements, UnknownAuthors.Instance)
    {
    }

    // US-8.9: sa imenom autora.
    public ListStudentAnnouncementsHandler(IStudentOfferingsReader offerings, IAnnouncementRepository announcements, IAnnouncementAuthorNames authors)
    {
        _offerings = offerings;
        _announcements = announcements;
        _authors = authors;
    }

    public async Task<IReadOnlyList<StudentAnnouncementDto>> HandleAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var result = new List<StudentAnnouncementDto>();
        foreach (var offering in await _offerings.ListActiveForStudentAsync(studentId, cancellationToken))
        {
            var rows = await _announcements.ListByOfferingAsync(offering.OfferingId, cancellationToken);
            foreach (var announcement in rows.Where(row => row.State == AnnouncementState.Published))
            {
                var author = await _authors.NameOfAsync(announcement.AuthorId, cancellationToken);
                result.Add(new StudentAnnouncementDto(announcement.Id, announcement.OfferingId, announcement.Title, announcement.Body, announcement.PublishedAt, author));
            }
        }

        return result.OrderByDescending(a => a.PublishedAt).ToArray();
    }

    private sealed class UnknownAuthors : IAnnouncementAuthorNames
    {
        public static readonly UnknownAuthors Instance = new();

        public Task<string> NameOfAsync(Guid authorId, CancellationToken cancellationToken = default) =>
            Task.FromResult(AnnouncementAuthor.Unknown);
    }
}
