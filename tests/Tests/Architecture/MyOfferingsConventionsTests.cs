using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Tests.Architecture;


[TestFixture]
public sealed class MyOfferingsConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Domain/Staff/Responsibility.cs",
        "src/Domain/Staff/TeachingAssignment.cs",
        "src/Domain/Staff/TeachingAssignmentErrorCodes.cs",
        "src/Domain/Staff/TeachingAssignmentService.cs",
        "src/Application/Engagements/IMyOfferingsQuery.cs",
        "src/Application/Engagements/IStaffOfferingsReader.cs",
        "src/Application/Engagements/ListMyOfferingsHandler.cs",
        "src/Application/Engagements/MyOfferingsDto.cs",
        "src/Application/Engagements/MyOfferingsErrorCodes.cs",
        "src/Application/Engagements/TeachingOfferingDto.cs",
        "src/Application/Home/RoleLabels.cs",
        "src/Infrastructure/Engagements/InMemoryStaffOfferingsReader.cs",
                "src/Infrastructure/Engagements/StaffOfferingsJsonFile.cs",
        "src/Infrastructure/Engagements/JsonStaffOfferingsReader.cs",
        "src/Infrastructure/Demo/DemoSession.cs",
        "src/Api/wwwroot/js/home-sections.js"
    };

    [Test]
    public void ProductionCode_WhenScanned_HasNoThrowNoReturnNullAndNoRecord()
    {
        // Arrange
        var root = FindRepositoryRoot();

        // Act + Assert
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

