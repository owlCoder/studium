using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-009, US-02: konzolna forma za izmenu sa popunjenim postojećim podacima.
/// </summary>
[TestFixture]
public sealed class EditMaterialDetailsFormTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private InMemoryMaterialRepository _repository = null!;
    private Material _material = null!;

    [SetUp]
    public async Task SetUp()
    {
        _repository = new InMemoryMaterialRepository();
        _material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", "Uvod");
        await _repository.AddAsync(_material);
    }

    private async Task<Material> StoredAsync() => (await _repository.GetByIdAsync(_material.Id)).Value;

    private async Task<(bool Saved, string Output)> RunFormAsync(
        string userInput,
        Guid? materialId = null,
        Guid? userId = null,
        IOfferingStaffChecker? readStaff = null,
        CancellationToken cancellationToken = default)
    {
        var staff = new InMemoryOfferingStaffChecker([(TeacherId, _material.CourseOfferingId)]);
        var output = new StringWriter();
        var form = new EditMaterialDetailsForm(
            new GetMaterialForStaffHandler(
                _repository,
                new InMemoryMaterialExternalLinkRepository(),
                new InMemoryMaterialAttachmentRepository(),
                readStaff ?? staff),
            new UpdateMaterialDetailsHandler(
                _repository,
                staff,
                new FixedTimeProvider(Now)),
            new StringReader(userInput),
            output);

        var saved = await form.RunAsync(userId ?? TeacherId, materialId ?? _material.Id, cancellationToken);
        return (saved, output.ToString());
    }

    // Korisnik bez prava ne sme da sazna ni naziv ni opis materijala.
    [Test]
    public async Task RunAsync_UserNotStaff_IsDeniedWithoutSeeingNameAndDescription()
    {
        var (saved, output) = await RunFormAsync("Novi naziv\n\n", userId: OtherUserId);

        var stored = await StoredAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.False);
            Assert.That(output.Trim(), Is.EqualTo(
                "Izmena nije sačuvana: Podatke materijala vidi samo nastavno osoblje izvođenja."));
            Assert.That(output, Does.Not.Contain("Predavanje 1"));
            Assert.That(output, Does.Not.Contain("Uvod"));
            Assert.That(stored.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(stored.LastModifiedAt, Is.Null);
        });
    }

    [Test]
    public async Task RunAsync_CancelledRequest_ReportsCancelledAndAsksNothing()
    {
        var (saved, output) = await RunFormAsync(
            "Novi naziv\n\n", cancellationToken: new CancellationToken(canceled: true));

        var stored = await StoredAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.False);
            Assert.That(output.Trim(), Is.EqualTo("Izmena nije sačuvana: Zahtev je otkazan."));
            Assert.That(stored.LastModifiedAt, Is.Null);
        });
    }

    [Test]
    public async Task RunAsync_SavedDetailsUnavailable_ChangeIsStillReportedAsSaved()
    {
        // Pravo čitanja je izgubljeno između čuvanja i ponovnog čitanja.
        var readStaff = new Mock<IOfferingStaffChecker>();
        readStaff
            .SetupSequence(s => s.IsStaffOnOfferingAsync(
                TeacherId, _material.CourseOfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        var (saved, output) = await RunFormAsync("Predavanje 2\n\n", readStaff: readStaff.Object);

        var stored = await StoredAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.True);
            Assert.That(stored.Name, Is.EqualTo("Predavanje 2"));
            Assert.That(output, Does.Contain("Izmena je sačuvana."));
            Assert.That(output, Does.Contain(
                "Izmenjeni podaci nisu prikazani: Podatke materijala vidi samo nastavno osoblje izvođenja."));
        });
    }

    // Čitanje je dozvoljeno, ali pravo izmene handler proverava ponovo.
    [Test]
    public async Task RunAsync_AccessLostBeforeSaving_ChangeIsNotSaved()
    {
        var readStaff = new InMemoryOfferingStaffChecker([(OtherUserId, _material.CourseOfferingId)]);

        var (saved, output) = await RunFormAsync("Novi naziv\n\n", userId: OtherUserId, readStaff: readStaff);

        var stored = (await _repository.GetByIdAsync(_material.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.False);
            Assert.That(output, Does.Contain("Izmena nije sačuvana: Samo nastavno osoblje izvođenja može menjati materijal."));
            Assert.That(stored.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(stored.LastModifiedAt, Is.Null);
        });
    }

    [Test]
    public async Task RunAsync_ShowsExistingValuesBeforeInput()
    {
        var (_, output) = await RunFormAsync("\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Naziv: Predavanje 1"));
            Assert.That(output, Does.Contain("Opis: Uvod"));
            Assert.That(output, Does.Contain("Novi naziv [Predavanje 1]"));
            Assert.That(output, Does.Contain("Poslednja izmena: nije menjan"));
        });
    }

    [Test]
    public async Task RunAsync_SavesNewNameAndDescription()
    {
        var (saved, output) = await RunFormAsync("Predavanje 2\nNovi opis\n");

        var stored = await StoredAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.True);
            Assert.That(stored.Name, Is.EqualTo("Predavanje 2"));
            Assert.That(stored.Description, Is.EqualTo("Novi opis"));
            Assert.That(stored.LastModifiedAt, Is.EqualTo(Now));
            Assert.That(output, Does.Contain("Izmena je sačuvana."));
            Assert.That(output, Does.Contain("Poslednja izmena: 10.11.2026. 10:00:00 UTC"));
        });
    }

    [Test]
    public async Task RunAsync_EmptyNameKeepsExistingName()
    {
        var (saved, _) = await RunFormAsync("\nNovi opis\n");

        var stored = await StoredAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.True);
            Assert.That(stored.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(stored.Description, Is.EqualTo("Novi opis"));
        });
    }

    [Test]
    public async Task RunAsync_ClearMarkerRemovesDescription()
    {
        var (saved, _) = await RunFormAsync($"\n{EditMaterialDetailsForm.ClearDescriptionMarker}\n");

        var stored = await StoredAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.True);
            Assert.That(stored.Description, Is.Empty);
        });
    }

    [TestCase("\n\n")]
    [TestCase("   \n   \n")]
    [TestCase("Predavanje 1\nUvod\n")]
    [TestCase("")]
    public async Task RunAsync_NoChangesDoesNotSaveOrSetModifiedTime(string userInput)
    {
        var (saved, output) = await RunFormAsync(userInput);

        var stored = await StoredAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.False);
            Assert.That(output, Does.Contain("Nema izmena."));
            Assert.That(stored.LastModifiedAt, Is.Null);
        });
    }

    [Test]
    public async Task RunAsync_UnknownMaterialReportsNotFound()
    {
        var (saved, output) = await RunFormAsync("Novo\n\n", Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.False);
            Assert.That(output, Does.Contain("Materijal nije pronađen."));
        });
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
