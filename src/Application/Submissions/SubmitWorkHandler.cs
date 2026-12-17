using Domain.Submissions;

namespace Application.Submissions;

/// <summary>
/// Obrađuje predaju individualnog rada (ST-012).
/// Student se uzima iz prijave (ICurrentUser), a vreme predaje iz sata (IClock),
/// nikad iz komande. Predaja je dozvoljena samo za objavljen zadatak
/// i najkasnije u trenutku isteka roka.
/// Povezani API koristi i proveru aktivnog članstva.
/// </summary>
public class SubmitWorkHandler
{
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IAssignmentReader _assignmentReader;
    private readonly ISubmissionRepository _repository;
    private readonly IEnrollmentChecker _enrollmentChecker;

    public SubmitWorkHandler(
        ICurrentUser currentUser,
        IClock clock,
        IAssignmentReader assignmentReader,
        IEnrollmentChecker enrollmentChecker,
        ISubmissionRepository repository)
    {
        _currentUser = currentUser;
        _clock = clock;
        _assignmentReader = assignmentReader;
        _enrollmentChecker = enrollmentChecker;
        _repository = repository;
    }

    public async Task<SubmitWorkResult> HandleAsync(SubmitWorkCommand command)
    {
        Guid studentId = await _currentUser.GetStudentIdAsync();
        if (studentId == Guid.Empty)
            return SubmitWorkResult.Fail("StudentIdentityRequired");

        DateTimeOffset submittedAt = _clock.UtcNow;

        // 1. Pročitamo zadatak na koji student predaje rad.
        AssignmentInfo? assignment = await _assignmentReader.GetByIdAsync(command.AssignmentId);

        // 2. Ako zadatak ne postoji, odbijamo predaju. Ništa se ne čuva.
        if (assignment == null)
        {
            return SubmitWorkResult.Fail("AssignmentNotFound");
        }

        // 3. Predaja je dozvoljena samo dok je zadatak objavljen (Published).
        //    Nacrt (Draft) i Zatvoren (Closed) se odbijaju. Ništa se ne čuva.
        if (assignment.State != AssignmentState.Published)
        {
            return SubmitWorkResult.Fail("AssignmentNotOpen");
        }

        if (!await _enrollmentChecker.IsActiveMemberAsync(studentId, assignment.OfferingId))
            return SubmitWorkResult.Fail("NotActiveMember");

        if (assignment.Deadline is not DateTimeOffset deadline)
            return SubmitWorkResult.Fail("AssignmentDeadlineMissing");

        // 4. Rok je uključiv, pa predaja tačno u trenutku roka prolazi.
        //    Sve posle roka se odbija. Ništa se ne čuva.
        if (submittedAt > deadline)
        {
            return SubmitWorkResult.Fail("DeadlinePassed");
        }

        // 5. Sve provere su prošle, pravimo predaju.
        var created = Submission.Create(
            Guid.NewGuid(),
            command.AssignmentId,
            studentId,
            command.Text,
            command.Attachments,
            submittedAt);

        // 6. Čuvamo predaju i vraćamo potvrdu studentu.
        if (!created.IsSuccess)
            return SubmitWorkResult.Fail(created.Error.Code);

        var submission = created.Value;
        var saved = await _repository.AddAsync(submission);
        if (!saved.IsSuccess)
            return SubmitWorkResult.Fail(saved.Error.Code);

        var confirmation = new SubmissionConfirmation(submission.Id, submission.SubmittedAt);
        return SubmitWorkResult.Ok(confirmation);
    }
}
