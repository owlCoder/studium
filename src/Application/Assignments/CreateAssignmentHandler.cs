using Domain.Results;

namespace Application.Assignments;

public sealed class CreateAssignmentHandler
{
    private static readonly Error CreationCanceled =
        new("AssignmentCreationCanceled", "Kreiranje zadatka je otkazano.");

    private readonly IAssignmentCreationAccess? _access;
    private readonly IAssignmentDraftWriter? _draftWriter;

    public CreateAssignmentHandler(IAssignmentCreationAccess? access, IAssignmentDraftWriter? draftWriter)
    {
        _access = access;
        _draftWriter = draftWriter;
    }

    public async Task<Result<Guid>> HandleAsync(
        CreateAssignmentCommand? command,
        CancellationToken cancellationToken = default)
    {
        var validation = CreateAssignmentValidator.Validate(command);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Error);

        if (_access is null || _draftWriter is null)
            return Result<Guid>.Failure(new("AssignmentCreationUnavailable",
                "Kreiranje zadatka trenutno nije dostupno."));

        if (cancellationToken.IsCancellationRequested)
            return Result<Guid>.Failure(CreationCanceled);

        var allowed = await _access.CanCreateAsync(command!.CourseOfferingId, cancellationToken);
        if (cancellationToken.IsCancellationRequested)
            return Result<Guid>.Failure(CreationCanceled);

        if (!allowed)
            return Result<Guid>.Failure(new("AssignmentCreationForbidden",
                "Nemate pravo da kreirate zadatak za ovo izvođenje."));

        var assignmentId = Guid.NewGuid();
        var saved = await _draftWriter.SaveAsync(assignmentId, command, cancellationToken);
        return saved.IsSuccess
            ? Result<Guid>.Success(assignmentId)
            : Result<Guid>.Failure(saved.Error);
    }
}
