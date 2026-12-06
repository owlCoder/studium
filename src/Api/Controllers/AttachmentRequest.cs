namespace Api.Controllers;

/// <summary>
/// Jedan prilog iz zahteva za predaju ili zamenu rada (ST-012).
/// </summary>
public class AttachmentRequest
{
    public string? FileName { get; set; }
    public string? FileType { get; set; }
    public long Size { get; set; }
}
