using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Engagements;
using Application.Enrollments;
using Domain.Staff;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Engagements;

[TestFixture]
public sealed class ListMyOfferingsHandlerTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _ers = Guid.NewGuid();
    private readonly Guid _oib = Guid.NewGuid();
    private readonly Guid _bp = Guid.NewGuid();

    private Mock<IStaffOfferingsReader> _staff = new();
    private Mock<IStudentOfferingsReader> _student = new();
    private ListMyOfferingsHandler _handler = new(new Mock<IStaffOfferingsReader>().Object, new Mock<IStudentOfferingsReader>().Object);

    [SetUp]
    public void SetUp()
    {
        _staff = new Mock<IStaffOfferingsReader>();
        _student = new Mock<IStudentOfferingsReader>();
        _handler = new ListMyOfferingsHandler(_staff.Object, _student.Object);
        StaffReturns();
        StudentReturns();
    }

    private void StaffReturns(params TeachingOfferingDto[] rows) =>
        _staff.Setup(x => x.ListActiveForUserAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(rows);

    private void StudentReturns(params EnrolledOfferingDto[] rows) =>
        _student.Setup(x => x.ListActiveForStudentAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(rows);

    [Test] // Test iz zadatka US-7.2: asistent na OIB, student na ERS i BP, na OIB upisan i kao student.
    public async Task HandleAsync_WhenUserTeachesAndStudies_ReturnsBothListsWithoutDuplicates()
    {
        StaffReturns(new TeachingOfferingDto(_oib, "Osnove informacione bezbednosti", "2026/27", Responsibility.Assistant));
        StudentReturns(
            new EnrolledOfferingDto(_ers, "Elementi razvoja softvera", "2026/27"),
            new EnrolledOfferingDto(_bp, "Baze podataka", "2026/27"),
            new EnrolledOfferingDto(_ers, "Elementi razvoja softvera", "2026/27"),
            new EnrolledOfferingDto(_oib, "Osnove informacione bezbednosti", "2026/27"));

        var result = ValueOf(await _handler.HandleAsync(_userId));

        var all = result.Teaching.Select(x => x.OfferingId).Concat(result.Enrolled.Select(x => x.OfferingId)).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(result.Teaching.Select(x => x.OfferingId), Is.EqualTo(new[] { _oib }));
            Assert.That(result.Enrolled.Select(x => x.OfferingId), Is.EquivalentTo(new[] { _ers, _bp }));
            Assert.That(all, Is.Unique);
        });
    }

    [Test]
    public async Task HandleAsync_WhenUserHasOfferings_ReturnsSuccessWithEmptyError()
    {
        StaffReturns(new TeachingOfferingDto(_oib, "Osnove informacione bezbednosti", "2026/27", Responsibility.Assistant));
        var result = await _handler.HandleAsync(_userId);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_WhenSeveralRolesOnSameOffering_ReturnsOneRowWithHighestRole()
    {

        StaffReturns(
            new TeachingOfferingDto(_ers, "Elementi razvoja softvera", "2026/27", Responsibility.Assistant),
            new TeachingOfferingDto(_ers, "Elementi razvoja softvera", "2026/27", Responsibility.ResponsibleTeacher),
            new TeachingOfferingDto(_ers, "Elementi razvoja softvera", "2026/27", Responsibility.Teacher));

        var result = ValueOf(await _handler.HandleAsync(_userId));
        Assert.Multiple(() =>
        {
            Assert.That(result.Teaching, Has.Count.EqualTo(1));
            Assert.That(result.Teaching[0].Role, Is.EqualTo(Responsibility.ResponsibleTeacher));
            Assert.That(result.Teaching[0].RoleName, Is.EqualTo("ResponsibleTeacher"));
        });
    }

    [Test]
    public async Task HandleAsync_WhenUserTeachesSeveralOfferings_SortsByYearThenName()
    {
        
        StaffReturns(
            new TeachingOfferingDto(_oib, "Osnove informacione bezbednosti", "2026/27", Responsibility.Teacher),
            new TeachingOfferingDto(_bp, "Baze podataka", "2025/26", Responsibility.Teacher),
            new TeachingOfferingDto(_ers, "Elementi razvoja softvera", "2026/27", Responsibility.Teacher));

   
        var result = ValueOf(await _handler.HandleAsync(_userId));

        Assert.That(result.Teaching.Select(x => x.CourseName), Is.EqualTo(new[]
        {
            "Elementi razvoja softvera",
            "Osnove informacione bezbednosti",
            "Baze podataka"
        }));
    }



    [Test]
    public async Task HandleAsync_WhenUserHasNoOfferings_ReturnsEmptyLists()
    {
       
        var result = ValueOf(await _handler.HandleAsync(_userId));

      
        Assert.Multiple(() =>
        {
            Assert.That(result.Teaching, Is.Empty);
            Assert.That(result.Enrolled, Is.Empty);
        });
    }

    [Test] // Negativan scenario: prazan ID korisnika je očekivani neuspeh, bez izuzetka i bez upita.
    public async Task HandleAsync_WhenUserIdIsEmpty_ReturnsUserRequiredWithEmptyLists()
    {
        
        var result = await _handler.HandleAsync(Guid.Empty);

     
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(MyOfferingsErrorCodes.UserRequired));
            Assert.That(result.Value, Has.Property("Teaching").Empty);
            Assert.That(result.Value, Has.Property("Enrolled").Empty);
        });
        _staff.Verify(x => x.ListActiveForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _student.Verify(x => x.ListActiveForStudentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test] // Negativan scenario: otkazan zahtev vraća kod, bez izuzetka i bez upita.
    public async Task HandleAsync_WhenRequestIsCancelled_ReturnsRequestCancelled()
    {

        using var source = new CancellationTokenSource();
        source.Cancel();

        var result = await _handler.HandleAsync(_userId, source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(MyOfferingsErrorCodes.RequestCancelled));
            Assert.That(result.Value, Has.Property("Teaching").Empty);
        });
        _staff.Verify(x => x.ListActiveForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test] // Princip D: korisnici handlera mogu da zavise samo od interfejsa.
    public void Handler_WhenCreated_ImplementsMyOfferingsQuery()
    {

        Assert.That(_handler, Is.InstanceOf<IMyOfferingsQuery>());
    }

    // Vrednost uspešnog rezultata; ako je nema, prazan objekat (bez null).
    private static MyOfferingsDto ValueOf(global::Domain.Common.Result<MyOfferingsDto> result) =>
        result.Value is MyOfferingsDto value ? value : new MyOfferingsDto();
}
