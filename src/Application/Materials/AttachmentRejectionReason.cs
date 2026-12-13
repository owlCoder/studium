namespace Application.Materials;

/// <summary>
/// Razlog odbijanja priloga prema <see cref="AttachmentUploadPolicy"/> (ST-009, US-05).
/// </summary>
public enum AttachmentRejectionReason
{
    /// <summary>Ekstenzija datoteke nije među dozvoljenim tipovima.</summary>
    UnsupportedType,

    /// <summary>Datoteka je veća od dozvoljene maksimalne veličine.</summary>
    TooLarge
}
