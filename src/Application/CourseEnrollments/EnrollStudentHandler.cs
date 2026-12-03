using Application.Interfaces;
using Domain.CourseEnrollments;

namespace Application.CourseEnrollments;

public record EnrollStudentCommand(Guid TeacherId, Guid CourseExecutionId, Guid StudentId);

/// <summary>
/// Slučaj upotrebe ST-006: nastavnik upisuje studenta na izvođenje predmeta.
/// </summary>
public sealed class EnrollStudentHandler
{
    private readonly ICourseEnrollmentRepository _repository;
    private readonly IOfferingAccessReader _offeringAccess;
    private readonly TimeProvider _time;

    public EnrollStudentHandler(
        ICourseEnrollmentRepository repository,
        IOfferingAccessReader offeringAccess,
        TimeProvider time)
    {
        _repository = repository;
        _offeringAccess = offeringAccess;
        _time = time;
    }

    public async Task<Result<Guid>> HandleAsync(EnrollStudentCommand command, CancellationToken cancellationToken = default)
    {
        if (command.TeacherId == Guid.Empty)
        {
            return Result<Guid>.Fail(EnrollmentErrorCodes.NotAuthenticated);
        }

        // Ovlašćenje se proverava u aplikacionom sloju, baš za navedeno izvođenje.
        var isTeacherOfOffering = await _offeringAccess.IsTeacherOfOfferingAsync(command.TeacherId, command.CourseExecutionId);
        if (!isTeacherOfOffering)
        {
            return Result<Guid>.Fail(EnrollmentErrorCodes.NotTeacherOfOffering);
        }

        var created = CourseEnrollment.Create(
            Guid.NewGuid(),
            command.CourseExecutionId,
            command.StudentId,
            _time.GetUtcNow().UtcDateTime);
        if (!created.Success)
        {
            return Result<Guid>.Fail(created.Error!);
        }

        var enrollment = created.Value!;

        // Atomska provera i upis u repozitorijumu; odbijen upis ne menja stanje.
        var added = await _repository.TryAddActiveEnrollmentAsync(enrollment, cancellationToken);
        if (!added)
        {
            return Result<Guid>.Fail(EnrollmentErrorCodes.AlreadyActiveEnrollment);
        }

        return Result<Guid>.Ok(enrollment.Id);
    }
}
