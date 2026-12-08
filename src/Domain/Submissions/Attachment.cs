using Domain.Results;

namespace Domain.Submissions;

/// <summary>
/// Metapodaci priloga uz predaju individualnog rada (ST-012).
/// </summary>
public sealed class Attachment
{
    public string FileName { get; }
    public string FileType { get; }
    public long Size { get; }

    private Attachment(string fileName, string fileType, long size)
    {
        FileName = fileName;
        FileType = fileType;
        Size = size;
    }

    public static Result<Attachment> Create(string? fileName, string? fileType, long size)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return Result<Attachment>.Failure(new("MissingAttachmentName", "Naziv priloga je obavezan."));
        if (string.IsNullOrWhiteSpace(fileType))
            return Result<Attachment>.Failure(new("MissingAttachmentType", "Tip priloga je obavezan."));
        if (size <= 0)
            return Result<Attachment>.Failure(new("InvalidAttachmentSize", "Prilog ne može biti prazan."));

        return Result<Attachment>.Success(new Attachment(fileName.Trim(), fileType.Trim(), size));
    }
}
