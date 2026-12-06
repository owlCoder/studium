using Application.Access;
using Domain.Assignments;
using Infrastructure.Demo;
using Infrastructure.Search;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// US-16: demo zadaci i materijali za pretragu postoje i pripadaju demo predmetima.
/// </summary>
[TestFixture]
public sealed class SearchDemoCatalogTests
{
    [Test]
    public void Assignments_HavePublishedAndDraft()
    {
        var assignments = SearchDemoCatalog.CreateAssignments();

        Assert.Multiple(() =>
        {
            Assert.That(assignments.Any(a => a.Status == AssignmentStatus.Published), Is.True);
            Assert.That(assignments.Any(a => a.Status == AssignmentStatus.Draft), Is.True);
            Assert.That(assignments.All(a => a.CourseOfferingId == DemoData.ErsId), Is.True);
        });
    }

    [Test]
    public void Materials_AreCompleteAndPublished()
    {
        var materials = SearchDemoCatalog.CreateMaterials();

        Assert.Multiple(() =>
        {
            Assert.That(materials.All(m => m.IsComplete), Is.True);
            Assert.That(materials.All(m => m.State == ContentState.Published), Is.True);
            Assert.That(materials.Select(m => m.OfferingId), Is.SubsetOf(new[] { DemoData.ErsId, DemoData.OibId }));
        });
    }

    [Test]
    public async Task DemoSources_FindKolokvijumInAssignmentsAndMaterials()
    {
        var assignments = new AssignmentSearchSource(new InMemoryAssignmentListReader(SearchDemoCatalog.CreateAssignments()));
        var materials = new InMemoryMaterialSearchSource(SearchDemoCatalog.CreateMaterials());

        var tasks = await assignments.SearchAsync("kolokvijum", null);
        var docs = await materials.SearchAsync("kolokvijum", null);

        Assert.Multiple(() =>
        {
            Assert.That(tasks.Single().Id, Is.EqualTo(SearchDemoCatalog.ErsKolokvijumDraftTaskId));
            Assert.That(docs.Single().Id, Is.EqualTo(SearchDemoCatalog.ErsKolokvijumMaterialId));
        });
    }
}
