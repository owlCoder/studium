namespace Application.Notifications;

/// <summary>
/// Podaci o objavljenom pregledu rada (ST-017, KT2 US-03).
/// </summary>
/// <param name="ReviewId">Pregled koji je objavljen.</param>
/// <param name="SubmissionId">Rad koji je pregledan.</param>
/// <param name="AuthorId">Student koji je predao rad.</param>
/// <param name="AssignmentTitle">Naziv zadatka na koji se rad odnosi.</param>
public sealed record ReviewPublishedEvent(
    Guid ReviewId,
    Guid SubmissionId,
    Guid AuthorId,
    string AssignmentTitle);
