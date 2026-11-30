using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Kada se objavi pregled rada, obaveštava samo autora tog rada (ST-017, KT2 US-03).
/// Opis sadrži samo naziv zadatka, bez ocene i komentara, jer se oni vide tek u pregledu.
/// Neispravni podaci ne obaraju aplikaciju: tada se ne upisuje ništa i vraća se 0.
/// </summary>
public sealed class ReviewPublishedNotifier
{
    private readonly RecordNotificationHandler _recordNotification;

    public ReviewPublishedNotifier(RecordNotificationHandler recordNotification)
    {
        _recordNotification = recordNotification;
    }

    /// <summary>
    /// Vraća broj upisanih obaveštenja: 1 za novu objavu, 0 ako je već obaveštenje postojalo
    /// ili ako podaci nisu ispravni.
    /// </summary>
    public Task<int> HandleAsync(
        ReviewPublishedEvent reviewPublished,
        CancellationToken cancellationToken = default)
    {
        if (!IsValid(reviewPublished))
            return Task.FromResult(0);

        var command = new RecordNotificationCommand(
            new[] { reviewPublished.AuthorId },
            NotificationEventType.ReviewPublished,
            new SourceReference(SourceType.Submission, reviewPublished.SubmissionId),
            $"Dostupan je pregled rada: {reviewPublished.AssignmentTitle.Trim()}",
            $"review-published:{reviewPublished.ReviewId}");

        return _recordNotification.HandleAsync(command, cancellationToken);
    }

    private static bool IsValid(ReviewPublishedEvent? e) =>
        e is not null
        && e.ReviewId != Guid.Empty
        && e.SubmissionId != Guid.Empty
        && e.AuthorId != Guid.Empty
        && !string.IsNullOrWhiteSpace(e.AssignmentTitle);
}
