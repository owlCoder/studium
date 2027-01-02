using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-009 (US-04, US-05): neispravna podešavanja priloga zaustavljaju pokretanje bez izuzetka
/// iz Program.cs (ADR-0005): poruka ide na standardni izlaz za greške, a izlazni kod je 1.
/// Test menja globalni Console.Error i Environment.ExitCode, pa ih vraća i ne radi paralelno.
/// </summary>
[TestFixture]
[NonParallelizable]
public sealed class MaterialAttachmentsStartupConfigTests
{
    private TextWriter _originalError = null!;
    private int _originalExitCode;
    private StringWriter _error = null!;

    [SetUp]
    public void SetUp()
    {
        _originalError = Console.Error;
        _originalExitCode = Environment.ExitCode;
        _error = new StringWriter();
        Console.SetError(_error);
    }

    [TearDown]
    public void TearDown()
    {
        Console.SetError(_originalError);
        Environment.ExitCode = _originalExitCode;
        _error.Dispose();
    }

    // Aplikacija se ne pokreće: Program.cs završava pre nego što napravi host.
    private static void StartWith(string key, string value)
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.UseSetting(key, value);
            });

        Assert.That(() => factory.Services, Throws.InvalidOperationException);
    }

    [Test]
    public void MissingStorageRootPath_StopsStartupWithMessageAndExitCode()
    {
        StartWith("MaterialAttachments:StorageRootPath", "");

        Assert.Multiple(() =>
        {
            Assert.That(_error.ToString(),
                Does.Contain("Nije zadat 'MaterialAttachments:StorageRootPath' (direktorijum za priloge)."));
            Assert.That(Environment.ExitCode, Is.EqualTo(1));
        });
    }

    [Test]
    public void InvalidMaxSize_StopsStartupWithMessageAndExitCode()
    {
        StartWith("MaterialAttachments:MaxSizeInBytes", "0");

        Assert.Multiple(() =>
        {
            Assert.That(_error.ToString(), Does.Contain("Podešavanja priloga nisu ispravna:"));
            Assert.That(Environment.ExitCode, Is.EqualTo(1));
        });
    }
}
