namespace Application.Assignments;

public sealed class PublishAssignmentHandler
{
    private readonly IAssignmentRepository _repository;
    private readonly IAssignmentPublicationAccess _access;

    public PublishAssignmentHandler(
        IAssignmentRepository repository,
        IAssignmentPublicationAccess access)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _access = access ?? throw new ArgumentNullException(nameof(access));
    }

    public async Task<PublishAssignmentResult> HandleAsync(
        Guid assignmentId,
        CancellationToken cancellationToken = default)
    {
        if (assignmentId == Guid.Empty)
            return PublishAssignmentResult.Failure("Identifikator zadatka je obavezan.");

        var assignment = await _repository.FindAsync(assignmentId, cancellationToken);

        if (assignment is null)
            return PublishAssignmentResult.Unavailable("Zadatak ne postoji.");

        if (!await _access.CanPublishAsync(assignment.CourseOfferingId, cancellationToken))
            return PublishAssignmentResult.Unavailable("Nemate pravo da objavite zadatak na ovom izvođenju predmeta.");

        // Memorijsko skladište deli atomsku granicu sa izmenom nacrta.
        // Ponovo se proveravaju aktuelni podaci, jer je provera prava asinhrona.
        if (_repository is IAssignmentPublicationWriter publicationWriter)
            return await publicationWriter.PublishAsync(assignmentId, cancellationToken);

        var publicationError = assignment.Publish();
        if (publicationError is not null)
            return PublishAssignmentResult.Failure(publicationError);

        await _repository.SaveAsync(assignment, cancellationToken);

        return PublishAssignmentResult.Success();
    }
}
