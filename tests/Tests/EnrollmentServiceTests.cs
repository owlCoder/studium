using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Application.Services;
using Domain.Enrollments;
using Infrastructure.CourseEnrollments;
using Infrastructure.Repositories;

namespace Tests;

[TestFixture]
public class EnrollmentServiceTests
{
    private static readonly DateTimeOffset EnrolledAt = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    private Guid _offeringId;
    private Guid _teacherId;
    private InMemoryOfferingAccessReader _access = null!;

    [SetUp]
    public void SetUp()
    {
        _offeringId = Guid.NewGuid();
        _teacherId = Guid.NewGuid();
        _access = new InMemoryOfferingAccessReader(new[] { (_teacherId, _offeringId) });
    }

    private static Enrollment NewEnrollment(Guid offeringId, DateTimeOffset? enrolledAt = null) =>
        Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), offeringId, enrolledAt ?? EnrolledAt).Value!;

    private EnrollmentService CreateService(InMemoryCourseEnrollmentRepository repository) =>
        new(repository, repository, _access);

    private EnrollmentService CreateService(params Enrollment[] enrollments) =>
        CreateService(new InMemoryCourseEnrollmentRepository(enrollments));

    // ---------- ST-006: spisak članova izvođenja ----------

    [Test]
    public async Task GetEnrollmentsAsync_ReturnsActiveAndEndedMembers_WithEnrolledAtAndStatus()
    {
        var active = NewEnrollment(_offeringId, EnrolledAt);
        var ended = NewEnrollment(_offeringId, EnrolledAt.AddDays(1));
        ended.End();
        var service = CreateService(active, ended);

        var result = await service.GetEnrollmentsAsync(_offeringId, _teacherId);

        Assert.That(result.IsSuccess, Is.True);
        var list = result.Value!;
        Assert.That(list, Has.Count.EqualTo(2), "Spisak sadrži i aktivne i prekinute članove.");

        var activeDto = list.Single(e => e.EnrollmentId == active.Id);
        Assert.That(activeDto.StudentId, Is.EqualTo(active.StudentId));
        Assert.That(activeDto.EnrolledAt, Is.EqualTo(EnrolledAt));
        Assert.That(activeDto.Status, Is.EqualTo(nameof(EnrollmentStatus.Active)));
        Assert.That(activeDto.IsActive, Is.True);

        var endedDto = list.Single(e => e.EnrollmentId == ended.Id);
        Assert.That(endedDto.EnrolledAt, Is.EqualTo(EnrolledAt.AddDays(1)));
        Assert.That(endedDto.Status, Is.EqualTo(nameof(EnrollmentStatus.Ended)));
        Assert.That(endedDto.IsActive, Is.False);
    }

    [Test]
    public async Task GetEnrollmentsAsync_ExcludesMembersOfOtherOffering()
    {
        var own = NewEnrollment(_offeringId);
        var other = NewEnrollment(Guid.NewGuid());
        var service = CreateService(own, other);

        var result = await service.GetEnrollmentsAsync(_offeringId, _teacherId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Select(e => e.EnrollmentId), Is.EqualTo(new[] { own.Id }));
    }

    [Test]
    public async Task GetEnrollmentsAsync_ReturnsEmptyList_WhenOfferingHasNoMembers()
    {
        var service = CreateService();

        var result = await service.GetEnrollmentsAsync(_offeringId, _teacherId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public async Task GetEnrollmentsAsync_Fails_WhenTeacherIsNotAssignedToOffering()
    {
        var service = CreateService(NewEnrollment(_offeringId));

        var result = await service.GetEnrollmentsAsync(_offeringId, Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True, "Nastavnik drugog izvođenja ne sme videti spisak.");
        Assert.That(result.Error, Is.EqualTo(EnrollmentServiceErrors.NotTeacherOfOffering));
    }

    [Test]
    public async Task GetEnrollmentsAsync_Fails_WhenTeacherIdIsEmpty()
    {
        var service = CreateService(NewEnrollment(_offeringId));

        var result = await service.GetEnrollmentsAsync(_offeringId, Guid.Empty);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentServiceErrors.NotAuthenticated));
    }

    // ---------- ST-006: prekid članstva ----------

    [Test]
    public async Task TerminateAsync_EndsActiveEnrollment_AndKeepsRecord()
    {
        var enrollment = NewEnrollment(_offeringId);
        var repository = new InMemoryCourseEnrollmentRepository(new[] { enrollment });
        var service = CreateService(repository);

        var result = await service.TerminateAsync(_offeringId, enrollment.Id, _teacherId);

        Assert.That(result.IsSuccess, Is.True);
        var stored = await repository.GetByIdAsync(enrollment.Id);
        Assert.That(stored, Is.Not.Null, "Prekid ne sme obrisati zapis.");
        Assert.That(stored!.Status, Is.EqualTo(EnrollmentStatus.Ended));
        Assert.That(stored.EnrolledAt, Is.EqualTo(EnrolledAt), "Datum upisa ostaje nepromenjen.");
    }

    [Test]
    public async Task TerminateAsync_Fails_WhenEnrollmentIsAlreadyEnded_AndStateIsUnchanged()
    {
        var enrollment = NewEnrollment(_offeringId);
        var repository = new InMemoryCourseEnrollmentRepository(new[] { enrollment });
        var service = CreateService(repository);
        await service.TerminateAsync(_offeringId, enrollment.Id, _teacherId);

        var second = await service.TerminateAsync(_offeringId, enrollment.Id, _teacherId);

        Assert.That(second.IsFailure, Is.True, "Ponovni prekid ne sme biti prijavljen kao uspeh.");
        Assert.That(second.Error, Is.EqualTo(EnrollmentErrors.AlreadyEnded));
        Assert.That(enrollment.Status, Is.EqualTo(EnrollmentStatus.Ended));
        Assert.That(await repository.GetByOfferingAsync(_offeringId), Has.Count.EqualTo(1),
            "Odbijen prekid ne sme dodati ni obrisati zapis.");
    }

    [Test]
    public async Task TerminateAsync_Fails_WhenTeacherIsNotAssignedToOffering()
    {
        var enrollment = NewEnrollment(_offeringId);
        var service = CreateService(enrollment);

        var result = await service.TerminateAsync(_offeringId, enrollment.Id, Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentServiceErrors.NotTeacherOfOffering));
        Assert.That(enrollment.IsActive, Is.True, "Status ne sme da se promeni.");
    }

    [Test]
    public async Task TerminateAsync_Fails_WhenTeacherIdIsEmpty()
    {
        var enrollment = NewEnrollment(_offeringId);
        var service = CreateService(enrollment);

        var result = await service.TerminateAsync(_offeringId, enrollment.Id, Guid.Empty);

        Assert.That(result.Error, Is.EqualTo(EnrollmentServiceErrors.NotAuthenticated));
        Assert.That(enrollment.IsActive, Is.True);
    }

    [Test]
    public async Task TerminateAsync_ReturnsNotFound_WhenEnrollmentBelongsToOtherOffering()
    {
        var enrollment = NewEnrollment(Guid.NewGuid());
        var service = CreateService(enrollment);

        var result = await service.TerminateAsync(_offeringId, enrollment.Id, _teacherId);

        Assert.That(result.Error, Is.EqualTo(EnrollmentServiceErrors.EnrollmentNotFound));
        Assert.That(enrollment.IsActive, Is.True, "Članstvo drugog izvođenja ne sme biti prekinuto.");
    }

    [Test]
    public async Task TerminateAsync_ReturnsNotFound_WhenEnrollmentDoesNotExist()
    {
        var service = CreateService();

        var result = await service.TerminateAsync(_offeringId, Guid.NewGuid(), _teacherId);

        Assert.That(result.Error, Is.EqualTo(EnrollmentServiceErrors.EnrollmentNotFound));
    }

    [Test]
    public async Task TerminateAsync_ChecksAccessBeforeLookingUpEnrollment()
    {
        // Granični slučaj: nastavnik bez prava ne sme saznati da li članstvo postoji (403, a ne 404).
        var service = CreateService();

        var result = await service.TerminateAsync(_offeringId, Guid.NewGuid(), Guid.NewGuid());

        Assert.That(result.Error, Is.EqualTo(EnrollmentServiceErrors.NotTeacherOfOffering));
    }
}
