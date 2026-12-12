using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolno preuzimanje priloga za studenta (ST-009, US-11, stavka 3): datoteka se čuva
/// pod izvornim nazivom u izabranom direktorijumu.
/// Ko sme da preuzme prilog (aktivan student, objavljen materijal, prilog pripada materijalu)
/// određuje <see cref="DownloadMaterialAttachmentHandler"/> iz priče o zaštiti pristupa (US-12),
/// a čuvanje na disk <see cref="AttachmentFileSaver"/>. Ovaj prikaz samo povezuje ta dva
/// koraka i saopštava ishod korisniku.
/// </summary>
public sealed class AttachmentDownloadView
{
    private readonly DownloadMaterialAttachmentHandler _handler;
    private readonly AttachmentFileSaver _saver;
    private readonly TextWriter _output;

    public AttachmentDownloadView(
        DownloadMaterialAttachmentHandler handler,
        AttachmentFileSaver saver,
        TextWriter output)
    {
        _handler = handler;
        _saver = saver;
        _output = output;
    }

    /// <summary>
    /// Preuzima prilog i vraća putanju sačuvane datoteke. Ako prilog nije dostupan, vraća neuspeh
    /// sa kodom iz <see cref="DownloadMaterialAttachmentHandler"/>,
    /// a ako čuvanje na disk ne uspe, neuspeh iz <see cref="AttachmentFileSaver"/>. Putanja je tada prazna.
    /// </summary>
    public async Task<MaterialResult<string>> DownloadAsync(
        Guid requestingUserId,
        Guid materialId,
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        var result = await _handler.HandleAsync(
            new DownloadMaterialAttachmentCommand(requestingUserId, materialId, attachmentId),
            cancellationToken);

        if (result.IsFailure)
        {
            // Razlog se prikazuje samo za odbijen pristup. Nepostojeći materijal ili prilog, nacrt i
            // nedostajući sadržaj daju istu poruku, kao što i API za sve njih vraća 404.
            _output.WriteLine(result.Error.Code == "materijal.pristup_odbijen"
                ? $"Prilog nije dostupan: {result.Error.Message}"
                : "Prilog nije dostupan.");
            return MaterialResult<string>.Failure(result.Error.Code, result.Error.Message, string.Empty);
        }

        var attachment = result.Value.Attachment;
        MaterialResult<string> saved;
        await using (result.Value.Content)
            saved = await _saver.SaveAsync(attachment.OriginalFileName, result.Value.Content, cancellationToken);

        if (saved.IsFailure)
        {
            _output.WriteLine($"Preuzimanje nije uspelo: {saved.Error.Message}");
            return saved;
        }

        _output.WriteLine(
            $"Preuzeto: {attachment.OriginalFileName} ({attachment.ContentType}, {FileSizeFormatter.Format(attachment.SizeInBytes)})");
        _output.WriteLine($"Sačuvano u: {saved.Value}");
        return saved;
    }
}
