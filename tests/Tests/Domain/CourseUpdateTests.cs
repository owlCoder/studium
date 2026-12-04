
using System;
using Domain.Courses;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
internal class CourseUpdateTests
{
    [Test]
    public void Update_ValidData_UpdatesCourseAndNormalizesCode()
    {
        var course = new Course(Guid.NewGuid(), "ERS-1", "Stari naziv", "Stari opis");
        var offeringLookup = new FakeCourseOfferingLookup();

        var result = course.Update(" ers-2 ", "Novi naziv", "Novi opis", offeringLookup);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Code, Is.EqualTo("ERS-2"));
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
        Assert.That(course.Description, Is.EqualTo("Novi opis"));
    }

    [Test]
    public void Update_BlankCodeOrName_ReturnsFailure()
    {
        var course = new Course(Guid.NewGuid(), "ERS-1", "Stari naziv");
        var offeringLookup = new FakeCourseOfferingLookup();

        var blankCodeResult = course.Update("", "Novi naziv", "Opis", offeringLookup);
        var blankNameResult = course.Update("ERS-2", "", "Opis", offeringLookup);

        Assert.That(blankCodeResult.IsFailure, Is.True);
        Assert.That(blankNameResult.IsFailure, Is.True);
    }

    [Test]
    public void Update_CodeChangedWithAnyOffering_ReturnsFailure()
    {
        var course = new Course(Guid.NewGuid(), "ERS-1", "Stari naziv");
        var offeringLookup = new FakeCourseOfferingLookup();
        offeringLookup.AddOffering(course.Id);

        var result = course.Update("ERS-2", "Novi naziv", "Novi opis", offeringLookup);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("povezan sa izvođenjem"));
        Assert.That(course.Code, Is.EqualTo("ERS-1"));
    }

    [Test]
    public void Update_SameCodeWithAnyOffering_Succeeds()
    {
        var course = new Course(Guid.NewGuid(), "ERS-1", "Stari naziv");
        var offeringLookup = new FakeCourseOfferingLookup();
        offeringLookup.AddOffering(course.Id);

        var result = course.Update("ERS-1", "Novi naziv", "Novi opis", offeringLookup);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Code, Is.EqualTo("ERS-1"));
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
    }

    [Test]
    public void Update_WhenOfferingLookupIsNull_ReturnsFailure()
    {
        var course = new Course(Guid.NewGuid(), "ERS-1", "Stari naziv");

        var result = course.Update("ERS-2", "Novi naziv", "Opis", null!);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Provera povezanih izvođenja"));
        Assert.That(course.Code, Is.EqualTo("ERS-1"));
    }

    [Test]
    public void Update_WhenNoOfferingsExist_AllowsCodeChange()
    {
        var course = new Course(Guid.NewGuid(), "ERS-1", "Stari naziv");
        var offeringLookup = new FakeCourseOfferingLookup();

        var result = course.Update("ERS-2", "Novi naziv", "Novi opis", offeringLookup);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Code, Is.EqualTo("ERS-2"));
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
        Assert.That(course.Description, Is.EqualTo("Novi opis"));
    }

    [Test]
    public void Update_SameCodeWithDifferentFormatting_DoesNotBlockUpdate()
    {
        var course = new Course(Guid.NewGuid(), "ERS-1", "Stari naziv");
        var offeringLookup = new FakeCourseOfferingLookup();
        offeringLookup.AddOffering(course.Id);

        var result = course.Update(" ers-1 ", "Novi naziv", "Novi opis", offeringLookup);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Code, Is.EqualTo("ERS-1"));
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
    }
}
