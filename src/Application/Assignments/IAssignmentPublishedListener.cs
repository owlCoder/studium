namespace Application.Assignments;

/// <summary>
/// Reakcija na objavu zadatka (ST-011). <see cref="PublishAssignmentHandler"/> ga poziva
/// posle uspešne objave, npr. da ST-017 obavesti studente. Ne sme da baci izuzetak
/// niti da promeni ishod objave. Dodato uz saglasnost tima ST-011.
/// </summary>
public interface IAssignmentPublishedListener
{
    Task AssignmentPublishedAsync(Guid assignmentId, CancellationToken cancellationToken = default);
}
