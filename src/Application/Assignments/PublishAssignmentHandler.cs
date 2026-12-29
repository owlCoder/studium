namespace Application.Assignments;

public sealed class PublishAssignmentHandler
{
    private readonly IAssignmentRepository _repository;
    private readonly IAssignmentPublicationAccess _access;
    private readonly IAssignmentPublishedListener _published;

    public PublishAssignmentHandler(
        IAssignmentRepository repository,
        IAssignmentPublicationAccess access)
        : this(repository, access, NoListener.Instance)
    {
    }

    /// <summary>
    /// ST-017 US-08 (uz saglasnost ST-011): posle uspešne objave javlja se
    /// <paramref name="published"/>, npr. da se studenti obaveste.
    /// </summary>
    public PublishAssignmentHandler(
        IAssignmentRepository repository,
        IAssignmentPublicationAccess access,
        IAssignmentPublishedListener published)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _published = published ?? NoListener.Instance;
    }

    public async Task<PublishAssignmentResult> HandleAsync(
        Guid assignmentId,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _repository.FindAsync(assignmentId, cancellationToken);

        if (assignment is null)
            return PublishAssignmentResult.Failure("Zadatak ne postoji.");

        if (!await _access.CanPublishAsync(assignment.CourseOfferingId, cancellationToken))
            return PublishAssignmentResult.Failure("Nemate pravo da objavite zadatak na ovom izvođenju predmeta.");

        // Memorijsko skladište deli atomsku granicu sa izmenom nacrta.
        // Ponovo se proveravaju aktuelni podaci, jer je provera prava asinhrona.
        if (_repository is IAssignmentPublicationWriter publicationWriter)
            return await AfterPublishAsync(
                await publicationWriter.PublishAsync(assignmentId, cancellationToken),
                assignmentId,
                cancellationToken);

        var publicationError = assignment.Publish();
        if (publicationError is not null)
            return PublishAssignmentResult.Failure(publicationError);

        await _repository.SaveAsync(assignment, cancellationToken);

        return await AfterPublishAsync(PublishAssignmentResult.Success(), assignmentId, cancellationToken);
    }

    // Samo uspešna objava se javlja; ishod objave ostaje isti.
    private async Task<PublishAssignmentResult> AfterPublishAsync(
        PublishAssignmentResult result,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        if (result.IsSuccess)
            await _published.AssignmentPublishedAsync(assignmentId, cancellationToken);

        return result;
    }

    /// <summary>Kada niko ne sluša objavu (stari konstruktor).</summary>
    private sealed class NoListener : IAssignmentPublishedListener
    {
        public static readonly NoListener Instance = new();

        public Task AssignmentPublishedAsync(Guid assignmentId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
