using NUnit.Framework;
using System.Text.RegularExpressions;

namespace Tests.Architecture;

/// <summary>
/// Tim 5 (ST-004 i ST-005): izvršiva provera pravila projekta.
/// 1) U kodu tima nema izuzetaka ni try/catch – greške idu kroz Result (ADR-0006).
/// 2) Slojevi zavise samo ka unutra: Domain ni od koga, Application samo od Domain.
/// Testovi se pokreću automatski na svakom zahtevu za spajanje (.github/workflows/dotnet.yml).
/// </summary>
[TestFixture]
public sealed class Tim5ConventionsTests
{
    // Folderi tima 5: svaki novi fajl u njima automatski ulazi u proveru.
    private static readonly string[] Folders =
    {
        "src/Domain/Academic",
        "src/Domain/Staff",
        "src/Application/Academic",
        "src/Application/Staff",
        "src/Infrastructure/Academic",
        "src/Infrastructure/Staff",
        "src/Infrastructure/Persistance",
        "src/Api/Academic"
    };


    // Pojedinačni fajlovi tima 5 u zajedničkim folderima.
    private static readonly string[] Files =
    {
        "src/Infrastructure/Demo/InitialAcademicData.cs",
        "src/ConsoleUi/St004Demo.cs",
        "src/ConsoleUi/AcademicYearsDemo.cs",
        "src/ConsoleUi/FullFlowDemo.cs",
        "src/ConsoleUi/PersistenceDemo.cs",
        "src/ConsoleUi/OfferingSearchDemo.cs",
        "src/ConsoleUi/St005Demo.cs",
        "src/ConsoleUi/Scenarios/St005Scenario.cs",
        "src/ConsoleUi/Scenarios/St005ReplacementScenario.cs",
        "src/ConsoleUi/Scenarios/St005RemovalScenario.cs"
    };

    // Folderi tima 5 koji su već bez null vrednosti. Kad član tima očisti svoj folder, dodaje se ovde.
    private static readonly string[] NullFreeFolders =
    {
        "src/Domain/Academic",
        "src/Domain/Staff",
        "src/Api/Academic"
    };

    [Test]
    public void Tim5Code_WhenScanned_HasNoExceptionsAndNoTryCatch()
    {
        // Arrange
        var root = FindRepositoryRoot();
        var sources = Tim5SourceFiles(root);

        // Act + Assert
        Assert.That(sources, Is.Not.Empty, "Nije pronađen nijedan fajl tima 5.");
        Assert.Multiple(() =>
        {
            foreach (var path in sources)
            {
                var file = Path.GetRelativePath(root, path);
                var source = File.ReadAllText(path);

                Assert.That(source, Does.Not.Match(@"\bthrow\b"), $"{file}: pronađen throw");
                Assert.That(source, Does.Not.Match(@"\bThrowIf"), $"{file}: pronađen ThrowIf...");
                Assert.That(source, Does.Not.Match(@"\btry\s*\{"), $"{file}: pronađen try blok");
                Assert.That(source, Does.Not.Match(@"\bcatch\s*[\(\{]"), $"{file}: pronađen catch blok");
            }
        });
    }


    [Test]
    public void Tim5NullFreeFolders_WhenScanned_HaveNoNullValues()
    {
        // Arrange
        var root = FindRepositoryRoot();
        var sources = CsFiles(root, NullFreeFolders);

        // Act + Assert
        Assert.That(sources, Is.Not.Empty, "Nije pronađen nijedan fajl u folderima bez null vrednosti.");
        Assert.Multiple(() =>
        {
            foreach (var path in sources)
            {
                var file = Path.GetRelativePath(root, path);
                // Komentari se ne proveravaju, da pitanje ili reč „null" u komentaru ne obori test.
                var source = Regex.Replace(File.ReadAllText(path), @"//.*", string.Empty);

                Assert.That(source, Does.Not.Match(@"\bis\s+(not\s+)?null\b"), $"{file}: pronađeno 'is null' ili 'is not null'");
                Assert.That(source, Does.Not.Match(@"=\s*null\b"), $"{file}: pronađeno poređenje ili dodela null");
                Assert.That(source, Does.Not.Match(@"\breturn\s+null\b"), $"{file}: pronađeno 'return null'");
                Assert.That(source, Does.Not.Match(@"\b(null|default)!"), $"{file}: pronađeno 'null!' ili 'default!'");
                Assert.That(source, Does.Not.Match(@"\.Value!"), $"{file}: pronađeno '.Value!'");
                Assert.That(source, Does.Not.Match(@"[\w>\]]\?[\s>,)]"), $"{file}: pronađen tip koji može biti null (T?)");
            }
        });
    }

    [Test]
    public void Tim5DomainAndApplication_WhenScanned_DoNotDependOnOuterLayers()
    {
        // Arrange
        var root = FindRepositoryRoot();
        var domainFolders = new[] { "src/Domain/Academic", "src/Domain/Staff" };
        var applicationFolders = new[] { "src/Application/Academic", "src/Application/Staff" };

        // Act + Assert
        Assert.Multiple(() =>
        {
            foreach (var path in CsFiles(root, domainFolders))
            {
                var source = File.ReadAllText(path);
                Assert.That(source, Does.Not.Match(@"(?m)^using\s+(Application|Infrastructure|Api|ConsoleUi)\b"),
                    $"{Path.GetRelativePath(root, path)}: Domain ne sme da zavisi od spoljnih slojeva");
            }

            foreach (var path in CsFiles(root, applicationFolders))
            {
                var source = File.ReadAllText(path);
                Assert.That(source, Does.Not.Match(@"(?m)^using\s+(Infrastructure|Api|ConsoleUi)\b"),
                    $"{Path.GetRelativePath(root, path)}: Application ne sme da zavisi od Infrastructure, Api ni ConsoleUi");
            }
        });
    }

    [Test]
    public void ProjectReferences_WhenRead_PointOnlyInward()
    {
    // Arrange
    var root = FindRepositoryRoot();
    var domainPath = Path.Combine(root, "src/Domain/Domain.csproj");
    var applicationPath = Path.Combine(root, "src/Application/Application.csproj");
    Assert.That(File.Exists(domainPath), Is.True, "Nije pronađen Domain.csproj.");
    Assert.That(File.Exists(applicationPath), Is.True, "Nije pronađen Application.csproj.");
    var domainProject = File.ReadAllText(domainPath);
    var applicationProject = File.ReadAllText(applicationPath);

    // Act + Assert
    Assert.Multiple(() =>
        {
            Assert.That(domainProject, Does.Not.Contain("ProjectReference"),
                "Domain ne sme da referencira nijedan drugi projekat.");
            Assert.That(applicationProject, Does.Not.Match(@"ProjectReference[^>]*(Infrastructure|Api|ConsoleUi)"),
                "Application sme da referencira samo Domain.");
        });
    }

    private static List<string> Tim5SourceFiles(string root)
    {
        var result = CsFiles(root, Folders);
        foreach (var file in Files)
        {
            var path = Path.Combine(root, file);
            if (File.Exists(path))
            {
                result.Add(path);
            }
        }

        return result;
    }

    private static List<string> CsFiles(string root, IEnumerable<string> folders)
    {
        var result = new List<string>();
        foreach (var folder in folders)
        {
            var path = Path.Combine(root, folder);
            if (Directory.Exists(path))
            {
                result.AddRange(Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories));
            }
        }

        return result;
    }

    private static string FindRepositoryRoot()
    {
        // Ide folder po folder nagore dok ne nađe Solution.sln (najviše 10 nivoa).
        var directory = TestContext.CurrentContext.TestDirectory;
        for (var level = 0; level < 10; level++)
        {
            if (File.Exists(Path.Combine(directory, "Solution.sln")))
            {
                return directory;
            }

            directory = Path.GetFullPath(Path.Combine(directory, ".."));
        }

        return TestContext.CurrentContext.TestDirectory;
    }
}
