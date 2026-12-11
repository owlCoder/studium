using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.CourseEnrollments;
using Application.DTOs;
using Application.Interfaces;
using Domain.Common;
using Domain.Enrollments;

namespace Application.Services;

/// <summary>
/// Poruke o odbijanju za spisak i prekid članstva (ST-006).
/// Ulazni sloj ih prevodi u HTTP status; prekid već prekinutog članstva vraća
/// <see cref="EnrollmentErrors.AlreadyEnded"/> iz domena.
/// </summary>
public static class EnrollmentServiceErrors
{
    public const string NotAuthenticated = "Korisnik nije autentifikovan.";
    public const string NotTeacherOfOffering = "Nemate pravo pristupa ovom izvođenju.";
    public const string EnrollmentNotFound = "Članstvo nije pronađeno ili ne pripada ovom izvođenju.";
}

/// <summary>
/// Spisak i prekid članstva na izvođenju predmeta (ST-006). Ne baca izuzetke (ADR-0006).
/// </summary>
public class EnrollmentService
{
    private readonly IEnrollmentRepository _repository;
    private readonly ICourseEnrollmentRepository _enrollments;
    private readonly IOfferingAccessReader _access;

    public EnrollmentService(
        IEnrollmentRepository repository,
        ICourseEnrollmentRepository enrollments,
        IOfferingAccessReader access)
    {
        _repository = repository;
        _enrollments = enrollments;
        _access = access;
    }

    /// <summary>
    /// Svi članovi izvođenja (aktivni i prekinuti) sa datumom upisa i statusom.
    /// Spisak vidi samo nastavnik tog izvođenja.
    /// </summary>
    public async Task<Result<IReadOnlyList<StudentEnrollmentDto>>> GetEnrollmentsAsync(Guid offeringId, Guid teacherId)
    {
        var access = await CheckTeacherAsync(offeringId, teacherId);
        if (access.IsFailure)
        {
            return Result<IReadOnlyList<StudentEnrollmentDto>>.Failure(access.Error);
        }

        var enrollments = await _enrollments.GetByOfferingAsync(offeringId);
        IReadOnlyList<StudentEnrollmentDto> list = enrollments
            .Select(StudentEnrollmentDto.FromEnrollment)
            .ToList();

        return Result<IReadOnlyList<StudentEnrollmentDto>>.Success(list);
    }

    /// <summary>
    /// Prekida aktivno članstvo; zapis ostaje sačuvan sa statusom Ended.
    /// Već prekinuto članstvo se odbija i stanje se ne menja.
    /// </summary>
    public async Task<Result> TerminateAsync(Guid offeringId, Guid enrollmentId, Guid teacherId)
    {
        var access = await CheckTeacherAsync(offeringId, teacherId);
        if (access.IsFailure)
        {
            return access;
        }

        var enrollment = await _repository.GetByIdAsync(enrollmentId);
        if (enrollment == null || enrollment.CourseOfferingId != offeringId)
        {
            return Result.Failure(EnrollmentServiceErrors.EnrollmentNotFound);
        }

        var ended = enrollment.End();
        if (ended.IsFailure)
        {
            return ended;
        }

        await _repository.SaveChangesAsync();
        return Result.Success();
    }

    private async Task<Result> CheckTeacherAsync(Guid offeringId, Guid teacherId)
    {
        if (teacherId == Guid.Empty)
        {
            return Result.Failure(EnrollmentServiceErrors.NotAuthenticated);
        }

        if (!await _access.IsTeacherOfOfferingAsync(teacherId, offeringId))
        {
            return Result.Failure(EnrollmentServiceErrors.NotTeacherOfOffering);
        }

        return Result.Success();
    }
}
