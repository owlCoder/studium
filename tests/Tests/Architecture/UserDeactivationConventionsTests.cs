using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Tests.Architecture;

[TestFixture]
public sealed class UserDeactivationConventionsTests
{
    private static readonly string[] WholeFiles =
    {
        "src/Domain/Users/User.Status.cs",
        "src/Domain/Users/UserErrors.cs",
        "src/Application/Users/IUserRepository.cs",
        "src/Application/Users/DeactivateUserHandler.cs"
    };

    private static readonly (string FilePath, string MethodSignature)[] Methods =
    {
        ("src/Application/Users/AdministratorGuard.cs", "public async Task<Result> AuthorizeAdministratorAsync("),
        ("src/Infrastructure/Users/InMemoryUserRepository.cs", "public Task<Result> TryDeactivateAsync("),
        ("src/Api/Users/UserEndpoint.cs", "private static IResult MapDeactivationError(")
    };

    [Test]
    public void ProductionCode_WhenScanned_HasNoThrowAndNoReturnNull()
    {
        var root = FindRepositoryRoot();

        Assert.Multiple(() =>
        {
            foreach (var file in WholeFiles)
            {
                var path = Path.Combine(root, file);
                Assert.That(File.Exists(path), Is.True, file);
                if (!File.Exists(path))
                {
                    continue;
                }

                var code = StripComments(File.ReadAllText(path));
                AssertNoForbiddenConstructs(code, file);
            }

            foreach (var (file, signature) in Methods)
            {
                var path = Path.Combine(root, file);
                Assert.That(File.Exists(path), Is.True, file);
                if (!File.Exists(path))
                {
                    continue;
                }

                var methodBody = ExtractMethodBlock(File.ReadAllText(path), signature);
                Assert.That(methodBody, Is.Not.Empty, $"{file} -> {signature}");
                AssertNoForbiddenConstructs(StripComments(methodBody), $"{file} ({signature})");
            }
        });
    }

    private static void AssertNoForbiddenConstructs(string source, string targetName)
    {
        Assert.That(source, Does.Not.Match(@"\bthrow\b"), targetName);
        Assert.That(source, Does.Not.Match(@"\bThrowIf"), targetName);
        Assert.That(source, Does.Not.Match(@"\breturn\s+null\s*;"), targetName);
    }

    private static string StripComments(string source)
    {
        var withoutBlockComments = Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        return Regex.Replace(withoutBlockComments, @"//.*?$", string.Empty, RegexOptions.Multiline);
    }

    private static string ExtractMethodBlock(string source, string signature)
    {
        var startIndex = source.IndexOf(signature, StringComparison.Ordinal);
        if (startIndex < 0)
        {
            return string.Empty;
        }

        var braceStart = source.IndexOf('{', startIndex);
        if (braceStart < 0)
        {
            return string.Empty;
        }

        var depth = 0;
        for (var i = braceStart; i < source.Length; i++)
        {
            if (source[i] == '{')
            {
                depth++;
            }
            else if (source[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return source.Substring(startIndex, i - startIndex + 1);
                }
            }
        }

        return string.Empty;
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
