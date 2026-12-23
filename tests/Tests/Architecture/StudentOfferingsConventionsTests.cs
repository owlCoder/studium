using NUnit.Framework;

namespace Tests.Architecture;

/// <summary>
/// Proverava da produkcioni kod US-7.1 ne prijavljuje očekivani neuspeh izuzetkom
/// i ne vraća null (neuspeh je Result sa kodom ili prazan objekat).
/// </summary>
[TestFixture]
public sealed class StudentOfferingsConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Domain/Common/Result.cs",
        "src/Domain/Offerings/Offering.cs",
        "src/Domain/Enrollments/Membership.cs",
        "src/Application/Enrollments/EnrolledOfferingDto.cs",
        "src/Application/Enrollments/IStudentOfferingsReader.cs",
        "src/Application/Enrollments/ListStudentOfferingsHandler.cs",
        "src/Application/Enrollments/StudentOfferingErrorCodes.cs",
<<<<<<< HEAD
        "src/Infrastructure/Enrollments/InMemoryStudentOfferingsReader.cs",
        // US-8.1: model i tabela obaveštenja
        "src/Domain/Announcements/Announcement.cs",
        "src/Application/Announcements/IAnnouncementRepository.cs",
        "src/Infrastructure/Announcements/AnnouncementJsonFile.cs",
        "src/Infrastructure/Announcements/JsonAnnouncementRepository.cs",
        "src/Infrastructure/Demo/AnnouncementDemoData.cs"
=======
        "src/Application/Enrollments/NonArchivedStudentOfferingsReader.cs",
        "src/Infrastructure/Enrollments/JsonStudentOfferingsReader.cs",
        "src/Infrastructure/Enrollments/StudentOfferingsJsonFile.cs"
>>>>>>> origin/main
    };

    [Test]
    public void ProductionCode_WhenScanned_HasNoThrowAndNoReturnNull()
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
            }
        });
    }

    private static string FindRepositoryRoot()
    {
        var directory = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(directory, "Solution.sln")) && Path.GetDirectoryName(directory) is string parent)
        {
            directory = parent;
        }

        return directory;
    }
}
