using Application.Interfaces;
using Domain.Common;
using Domain.Enrollments;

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
            return Result<Guid>.Failure(EnrollmentErrorCodes.NotAuthenticated);
        }

        // Ovlašćenje se proverava u aplikacionom sloju, baš za navedeno izvođenje.
        var isTeacherOfOffering = await _offeringAccess.IsTeacherOfOfferingAsync(command.TeacherId, command.CourseExecutionId);
        if (!isTeacherOfOffering)
        {
            return Result<Guid>.Failure(EnrollmentErrorCodes.NotTeacherOfOffering);
        }

        var created = Enrollment.Create(
            Guid.NewGuid(),
            command.StudentId,
            command.CourseExecutionId,
            _time.GetUtcNow());
        if (created.IsFailure)
        {
            // Poruka iz domena je za čoveka; API-ju vraćamo stabilan kod.
            return Result<Guid>.Failure(EnrollmentErrorCodes.InvalidEnrollmentData);
        }

        var enrollment = created.Value!;

        // Atomska provera i upis u repozitorijumu; odbijen upis ne menja stanje.
        var added = await _repository.TryAddActiveEnrollmentAsync(enrollment, cancellationToken);
        if (!added)
        {
            return Result<Guid>.Failure(EnrollmentErrorCodes.AlreadyActiveEnrollment);
        }

        return Result<Guid>.Success(enrollment.Id);
    }
}
