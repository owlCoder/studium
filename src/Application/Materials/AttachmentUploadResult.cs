namespace Application.Materials;

/// <summary>
/// Rezultat otpremanja jedne datoteke (ST-009, US-06): sačuvano / nije sačuvano.
/// Nastavnik iz rezultata tačno vidi koji su prilozi sačuvani, kako ne bi mislio
/// da je materijal kompletan kada nije.
/// </summary>
public sealed class AttachmentUploadResult
{
    public AttachmentUploadResult(
        string originalFileName,
        bool saved,
        string message,
        UploadedAttachment attachment)
    {
        OriginalFileName = originalFileName;
        Saved = saved;
        Message = message;
        Attachment = attachment;
    }

    /// <summary>Naziv datoteke kakav je poslat.</summary>
    public string OriginalFileName { get; }

    /// <summary><c>true</c> samo ako je datoteka sačuvana i vezana za materijal.</summary>
    public bool Saved { get; }

    /// <summary>Poruka za korisnika o ishodu za ovu datoteku.</summary>
    public string Message { get; }

    /// <summary>
    /// Sačuvani prilog; prazan prilog (<see cref="Guid.Empty"/>) kada datoteka nije sačuvana.
    /// Da li je datoteka sačuvana određuje <see cref="Saved"/>.
    /// </summary>
    public UploadedAttachment Attachment { get; }

    public static AttachmentUploadResult Success(UploadedAttachment attachment) =>
        new(attachment.OriginalFileName, true,
            $"Datoteka '{attachment.OriginalFileName}' je sačuvana.", attachment);

    public static AttachmentUploadResult Failure(string originalFileName, string message) =>
        new(originalFileName, false, message, new UploadedAttachment());
}
