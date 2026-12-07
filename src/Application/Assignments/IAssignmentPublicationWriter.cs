namespace Application.Assignments;

// Dodatna mogućnost repozitorijuma: proveri i objavi aktuelni zapis
// u istoj atomskoj operaciji koja se usklađuje sa izmenama nacrta.
public interface IAssignmentPublicationWriter
{
    Task<PublishAssignmentResult> PublishAsync(Guid assignmentId,
        CancellationToken cancellationToken = default);
}
