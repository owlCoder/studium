namespace Application.Materials;

/// <summary>
/// Zahtev za otpremanje jedne ili više datoteka u materijal (ST-009, US-04).
/// </summary>
public sealed class UploadMaterialAttachmentsCommand
{
    public UploadMaterialAttachmentsCommand(Guid requestingUserId, Guid materialId, IReadOnlyList<UploadedFile> files)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
        Files = files;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
    public IReadOnlyList<UploadedFile> Files { get; }
}

/// <summary>
/// Jedna datoteka iz zahteva za otpremanje. Sadržaj se otvara tek kada dođe red
/// na tu datoteku, pa sloj <c>Application</c> ne zavisi od HTTP tipova.
/// </summary>
public sealed class UploadedFile
{
    public UploadedFile(string fileName, string contentType, long length, Func<Stream> openReadStream)
    {
        FileName = fileName;
        ContentType = contentType;
        Length = length;
        OpenReadStream = openReadStream;
    }

    public string FileName { get; }
    public string ContentType { get; }

    /// <summary>
    /// Veličina koju prijavljuje ulaz (npr. multipart deo);
    /// stvarna veličina se ponovo meri pri čuvanju (US-05).
    /// </summary>
    public long Length { get; }

    public Func<Stream> OpenReadStream { get; }
}

/// <summary>
/// Sačuvan prilog, kako se vraća pozivaocu nakon otpremanja.
/// </summary>
public sealed class UploadedAttachment
{
    /// <summary>
    /// Prazan prilog, za datoteku koja nije sačuvana (ADR-0005): nije pravi prilog, nema identifikator.
    /// </summary>
    public UploadedAttachment() { }

    public UploadedAttachment(Guid id, string originalFileName, string contentType, long sizeInBytes)
    {
        Id = id;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        SizeInBytes = sizeInBytes;
    }

    public Guid Id { get; }
    public string OriginalFileName { get; } = string.Empty;
    public string ContentType { get; } = string.Empty;
    public long SizeInBytes { get; }
}
