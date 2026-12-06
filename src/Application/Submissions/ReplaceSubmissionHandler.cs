using Domain.Submissions;

namespace Application.Submissions;

/// <summary>
/// Zamena predatog rada (ST-012).
/// Student menja svoju važeću predaju novom verzijom.
/// Student se uzima iz prijave (ICurrentUser), pa može da zameni samo sopstvenu predaju.
/// Vreme nove verzije se uzima iz sata (IClock).
/// Zamena nije dozvoljena za zatvoren zadatak ni posle isteka roka.
/// </summary>
public class ReplaceSubmissionHandler
{
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IAssignmentReader _assignmentReader;
    private readonly ISubmissionRepository _repository;

    public ReplaceSubmissionHandler(
        ICurrentUser currentUser,
        IClock clock,
        IAssignmentReader assignmentReader,
        ISubmissionRepository repository)
    {
        _currentUser = currentUser;
        _clock = clock;
        _assignmentReader = assignmentReader;
        _repository = repository;
    }

    public async Task<SubmitWorkResult> HandleAsync(SubmitWorkCommand command)
    {
        Guid studentId = await _currentUser.GetStudentIdAsync();
        DateTimeOffset replacedAt = _clock.UtcNow;

        // 1. Bez prijavljenog studenta nema zamene.
        if (studentId == Guid.Empty)
        {
            return SubmitWorkResult.Fail("StudentIdentityRequired");
        }

        // 2. Pročitamo zadatak. Ako ne postoji, odbijamo zamenu.
        AssignmentInfo? assignment = await _assignmentReader.GetByIdAsync(command.AssignmentId);
        if (assignment == null)
        {
            return SubmitWorkResult.Fail("AssignmentNotFound");
        }

        // 3. Za zadatak u stanju Zatvoren zamena nije dozvoljena.
        if (assignment.State == AssignmentState.Closed)
        {
            return SubmitWorkResult.Fail("AssignmentClosed");
        }

        // 4. Rok je uključiv kao kod predaje: zamena tačno u trenutku roka prolazi.
        //    Sve posle roka se odbija.
        if (replacedAt > assignment.Deadline)
        {
            return SubmitWorkResult.Fail("DeadlinePassed");
        }

        // 5. Tražimo važeću predaju prijavljenog studenta za ovaj zadatak.
        //    Tuđa predaja se ovde nikad ne nalazi, jer tražimo samo po studentu iz prijave.
        Submission? current = await _repository.FindCurrentAsync(command.AssignmentId, studentId);
        if (current == null || current.StudentId != studentId)
        {
            return SubmitWorkResult.Fail("SubmissionNotFound");
        }

        // 6. Pravimo novu verziju predaje. Ista pravila važe kao za prvu predaju.
        var created = Submission.Create(
            Guid.NewGuid(),
            command.AssignmentId,
            studentId,
            command.Text,
            command.Attachments,
            replacedAt);

        if (!created.IsSuccess)
        {
            return SubmitWorkResult.Fail(created.Error.Code);
        }

        // 7. Nova verzija postaje važeća umesto stare.
        //    Ako zamena ne uspe, stara predaja ostaje važeća.
        Submission replacement = created.Value;
        var replaced = await _repository.ReplaceAsync(current, replacement);
        if (!replaced.IsSuccess)
        {
            return SubmitWorkResult.Fail(replaced.Error.Code);
        }

        var confirmation = new SubmissionConfirmation(replacement.Id, replacement.SubmittedAt);
        return SubmitWorkResult.Ok(confirmation);
    }
}
