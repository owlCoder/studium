using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Tests.Architecture;


[TestFixture]
public sealed class AnnouncementDraftConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Application/Announcements/AnnouncementDraftDto.cs",
        "src/Application/Announcements/ICreateAnnouncementDraft.cs",
        "src/Application/Announcements/CreateAnnouncementDraftHandler.cs",
        "src/Api/Announcements/CreateAnnouncementDraftRequest.cs",
        "src/Api/Announcements/CreateAnnouncementDraftEndpoint.cs"
    };



    [Test]
    public void ProductionCode_WhenScanned_HasNoThrowNoReturnNullAndNoRecord()
    {
        var root = FindRepositoryRoot();

        Assert.Multiple(() =>
        {
            foreach (var file in Files)
            {
                var path = Path.Combine(root, file);
                Assert.That(File.Exists(path), Is.True, file);
                if (!File.Exists(path))
                {
                    continue;

                }

                var source = File.ReadAllText(path);
                Assert.That(source, Does.Not.Match(@"\bthrow\b"), file);
                Assert.That(source, Does.Not.Match(@"\bThrowIf"), file);
                Assert.That(source, Does.Not.Match(@"\breturn\s+null\s*;"), file);
                Assert.That(source, Does.Not.Match(@"\brecord\b|\bwith\s*\{"), file);
            }
        });


    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Solution.sln")))
        {
            directory = directory.Parent;

        }

        return directory?.FullName ?? TestContext.CurrentContext.TestDirectory;
    }

}
