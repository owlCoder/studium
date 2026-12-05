using Domain.Common;
namespace Application.Enrollments;

/// <summary>
/// US-7.1: izvođenja na koja je prijavljeni student upisan.
/// ID studenta dolazi iz sesije (US-7.5), nikada iz parametra zahteva.
/// Očekivani neuspeh vraća kao Result sa kodom, bez izuzetaka.
/// </summary>
public sealed class ListStudentOfferingsHandler
{
    private static readonly IReadOnlyList<EnrolledOfferingDto> None = Array.Empty<EnrolledOfferingDto>();
    private readonly IStudentOfferingsReader _reader;

    public ListStudentOfferingsHandler(IStudentOfferingsReader reader)
    {
        _reader = reader;
    }

    public async Task<Result<IReadOnlyList<EnrolledOfferingDto>>> HandleAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        if (studentId == Guid.Empty)
        {
            return Result<IReadOnlyList<EnrolledOfferingDto>>.Failure(StudentOfferingErrorCodes.StudentRequired, None);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Result<IReadOnlyList<EnrolledOfferingDto>>.Failure(StudentOfferingErrorCodes.RequestCancelled, None);
        }

        var offerings = await _reader.ListActiveForStudentAsync(studentId, cancellationToken);

        IReadOnlyList<EnrolledOfferingDto> sorted = offerings
               .DistinctBy(offering => offering.OfferingId)
               .OrderByDescending(offering => offering.AcademicYear, StringComparer.Ordinal)
               .ThenBy(offering => offering.CourseName, StringComparer.OrdinalIgnoreCase)
               .ToArray();

        return Result<IReadOnlyList<EnrolledOfferingDto>>.Success(sorted);
    }
}
