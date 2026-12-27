using Application.Materials;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-010, US-12: putanja od korena izvođenja do fascikle.
/// </summary>
[TestFixture]
public sealed class MaterialFolderPathTests
{
    // Struktura: koren → Vežbe → Vežba 1 → Rešenja; koren → Ispit → Rešenja (isti naziv, druga fascikla).
    private static readonly MaterialFolderNode Solutions = Folder("Rešenja");
    private static readonly MaterialFolderNode FirstExercise = Folder("Vežba 1", Solutions);
    private static readonly MaterialFolderNode Exercises = Folder("Vežbe", FirstExercise);
    private static readonly MaterialFolderNode ExamSolutions = Folder("Rešenja");
    private static readonly MaterialFolderNode Exam = Folder("Ispit", ExamSolutions);
    private static readonly MaterialFolderNode Root = new(Guid.Empty, string.Empty, [Exercises, Exam], []);

    private static MaterialFolderNode Folder(string name, params MaterialFolderNode[] folders) =>
        new(Guid.NewGuid(), name, folders, []);

    [Test]
    public void Find_Root_ReturnsOnlyRoot()
    {
        var path = MaterialFolderPath.Find(Root, Guid.Empty);

        Assert.That(path.IsSuccess, Is.True);
        Assert.That(path.Value, Is.EqualTo(new[] { Root }));
    }

    [Test]
    public void Find_FolderInRoot_ReturnsRootAndFolder()
    {
        var path = MaterialFolderPath.Find(Root, Exam.Id);

        Assert.That(path.Value, Is.EqualTo(new[] { Root, Exam }));
    }

    [Test]
    public void Find_NestedFolder_ReturnsEveryLevelInOrder()
    {
        var path = MaterialFolderPath.Find(Root, Solutions.Id);

        Assert.That(path.Value, Is.EqualTo(new[] { Root, Exercises, FirstExercise, Solutions }));
    }

    // Naziv je jedinstven samo na svom nivou, pa se fascikla traži po identifikatoru.
    [Test]
    public void Find_SameNameInAnotherFolder_ReturnsPathOfRequestedFolder()
    {
        var path = MaterialFolderPath.Find(Root, ExamSolutions.Id);

        Assert.That(path.Value, Is.EqualTo(new[] { Root, Exam, ExamSolutions }));
    }

    [Test]
    public void Find_FolderNotInStructure_ReturnsNotFoundWithEmptyPath()
    {
        var path = MaterialFolderPath.Find(Root, Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(path.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
            Assert.That(path.Value, Is.Empty);
        });
    }
}
