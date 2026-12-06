namespace Api.Controllers;

/// <summary>
/// Podaci koje student šalje kad predaje ili menja rad (ST-012).
/// Nema StudentId, jer se student uzima iz prijave.
/// </summary>
public class SubmissionRequest
{
    public string? Text { get; set; }
    public List<AttachmentRequest>? Attachments { get; set; }
}
