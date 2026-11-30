namespace Domain.Materials;

/// <summary>
/// Prilog nastavnog materijala (ST-009, US-04).
/// Čuva izvorni naziv, tip i veličinu datoteke, kao i ključ pod kojim je
/// sadržaj sačuvan u skladištu datoteka. Prilog nema sopstvena prava pristupa:
/// nasleđuje pravo pristupa materijala kome pripada.
/// Ograničenja dozvoljenih tipova i maksimalne veličine nisu deo ovog modela (US-05).
/// Model ne proverava podatke, nego to rade handleri UploadMaterialAttachmentsHandler i AttachFileToMaterialHandler.
/// </summary>
public sealed class MaterialAttachment
{
    public Guid Id { get; }

    public Guid MaterialId { get; }

    /// <summary>
    /// Naziv datoteke kakav je poslao nastavnik; koristi se za prikaz i preuzimanje,
    /// a ne kao putanja u skladištu.
    /// </summary>
    public string OriginalFileName { get; } = string.Empty;

    /// <summary>
    /// Tip sadržaja (MIME), npr. <c>application/pdf</c>.
    /// </summary>
    public string ContentType { get; } = string.Empty;

    /// <summary>
    /// Veličina sadržaja u bajtovima.
    /// </summary>
    public long SizeInBytes { get; }

    /// <summary>
    /// Ključ sadržaja u skladištu datoteka (<c>IAttachmentFileStorage</c>).
    /// </summary>
    public string StorageKey { get; } = string.Empty;
    public MaterialAttachment() { }

    public MaterialAttachment(
        Guid id,
        Guid materialId,
        string originalFileName,
        string contentType,
        long sizeInBytes,
        string storageKey)
    {
        Id = id;
        MaterialId = materialId;
        OriginalFileName = originalFileName.Trim();
        ContentType = contentType.Trim();
        SizeInBytes = sizeInBytes;
        StorageKey = storageKey;
    }
}
