using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Tests.Architecture;


[TestFixture]
public sealed class StaffAnnouncementsConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Application/Announcements/AnnouncementStateLabels.cs",
        "src/Application/Announcements/ListStaffAnnouncementsErrorCodes.cs",
        "src/Application/Announcements/StaffAnnouncementDto.cs",
        "src/Application/Announcements/IListStaffAnnouncements.cs",
        "src/Application/Announcements/ListStaffAnnouncementsHandler.cs",
        "src/Api/Announcements/StaffAnnouncementsEndpoint.cs"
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
                Assert.That(source, Does.Not.Match(@"\?\?|null!"), file);
            }

        });



    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is DirectoryInfo current && !File.Exists(Path.Combine(current.FullName, "Solution.sln")))
        {
            directory = current.Parent;
        }
        return directory is DirectoryInfo found ? found.FullName : TestContext.CurrentContext.TestDirectory;
    }

}

