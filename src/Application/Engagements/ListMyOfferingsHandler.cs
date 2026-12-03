using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Enrollments;
using Domain.Common;

namespace Application.Engagements;

/// <summary>
/// US-7.2: izvođenja na kojima je prijavljeni korisnik angažovan, i izvođenja na koja je
/// upisan kao student (upit iz US-7.1). ID korisnika dolazi iz sesije (US-7.5), nikada iz zahteva.
/// </summary>
public sealed class ListMyOfferingsHandler : IMyOfferingsQuery
{
    private readonly IStaffOfferingsReader _staffReader;
    private readonly IStudentOfferingsReader _studentReader;

    public ListMyOfferingsHandler(IStaffOfferingsReader staffReader, IStudentOfferingsReader studentReader)
    {
        _staffReader = staffReader;
        _studentReader = studentReader;

    }

    public async Task<Result<MyOfferingsDto>> HandleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Result<MyOfferingsDto>.Failure(MyOfferingsErrorCodes.RequestCancelled, new MyOfferingsDto());

        if (userId == Guid.Empty)
            return Result<MyOfferingsDto>.Failure(MyOfferingsErrorCodes.UserRequired, new MyOfferingsDto());

        var staffRows = await _staffReader.ListActiveForUserAsync(userId, cancellationToken);
        var studentRows = await _studentReader.ListActiveForStudentAsync(userId, cancellationToken);

        var teaching = HighestRolePerOffering(staffRows);
        var enrolled = EnrolledWithoutTeaching(studentRows, teaching);

        return Result<MyOfferingsDto>.Success(new MyOfferingsDto(teaching, enrolled));
    }

    // Više aktivnih angažovanja na istom izvođenju daje jedan red sa najvišom ulogom.
    private static IReadOnlyList<TeachingOfferingDto> HighestRolePerOffering(IEnumerable<TeachingOfferingDto> rows)
    {
        return rows
            .GroupBy(row => row.OfferingId)
            .Select(group => group.OrderBy(row => row.Role).First())
            .OrderByDescending(row => row.AcademicYear, StringComparer.Ordinal)
            .ThenBy(row => row.CourseName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    }

    // Bez duplikata: izvođenje na kom korisnik predaje ide samo u „Predajem”.
    private static IReadOnlyList<EnrolledOfferingDto> EnrolledWithoutTeaching(IEnumerable<EnrolledOfferingDto> rows, IReadOnlyList<TeachingOfferingDto> teaching)
    {
        var teachingIds = teaching.Select(row => row.OfferingId).ToHashSet();

        return rows
            .Where(row => !teachingIds.Contains(row.OfferingId))
            .DistinctBy(row => row.OfferingId)
            .OrderByDescending(row => row.AcademicYear, StringComparer.Ordinal)
            .ThenBy(row => row.CourseName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

}

