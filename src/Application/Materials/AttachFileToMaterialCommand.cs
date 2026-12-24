namespace Application.Materials;

/// <summary>
/// Zahtev za vezivanje jedne datoteke za materijal (ST-009, US-06).
/// </summary>
public sealed class AttachFileToMaterialCommand
{
    public AttachFileToMaterialCommand(
        Guid materialId,
        string originalFileName,
        string contentType,
        Stream content)
    {
        MaterialId = materialId;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        Content = content;
    }

    public Guid MaterialId { get; }
    public string OriginalFileName { get; }
    public string ContentType { get; }

    /// <summary>
    /// Sadržaj datoteke; pozivalac ostaje njegov vlasnik.
    /// </summary>
    public Stream Content { get; }
}
