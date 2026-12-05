using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Courses;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class CourseDeactivationTests
{
    private static Course ActiveErs() =>
        new(Guid.NewGuid(), "ERS", "Elementi razvoja softvera", "Opis predmeta");

    // ---------- Pozitivni scenariji ----------

    [Test, Category("Pozitivan")]
    public void Deactivate_MakesActiveCourseInactive()
    {
        var course = ActiveErs();

        course.Deactivate();

        Assert.That(course.IsActive, Is.False);
    }

    [Test, Category("Pozitivan")]
    public void Deactivate_ChangesOnlyActivity_CatalogRecordStaysIntact()
    {
        // Primer ERS: kataloški zapis ostaje isti, menja se samo aktivnost.
        var id = Guid.NewGuid();
        var course = new Course(id, "ERS", "Elementi razvoja softvera", "Opis predmeta");

        course.Deactivate();

        Assert.Multiple(() =>
        {
            Assert.That(course.Id, Is.EqualTo(id));
            Assert.That(course.Code, Is.EqualTo("ERS"));
            Assert.That(course.Name, Is.EqualTo("Elementi razvoja softvera"));
            Assert.That(course.Description, Is.EqualTo("Opis predmeta"));
        });
    }

    [Test, Category("Pozitivan")]
    public void Deactivate_ThenActivate_MakesCourseActiveAgain()
    {
        var course = ActiveErs();

        course.Deactivate();
        course.Activate();

        Assert.That(course.IsActive, Is.True);
    }

    // ---------- Negativni (granični) scenariji ----------

    [Test, Category("Negativan")]
    public void Deactivate_OnAlreadyInactiveCourse_KeepsItInactive()
    {
        var course = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera", isActive: false);

        course.Deactivate();

        Assert.That(course.IsActive, Is.False);
    }
}
