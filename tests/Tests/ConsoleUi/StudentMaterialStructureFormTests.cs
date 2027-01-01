using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, struktura za studenta: konzolni prikaz stabla sa otvaranjem materijala.
/// </summary>
[TestFixture]
public sealed class StudentMaterialStructureFormTests
{
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid EmptyOfferingId = Guid.NewGuid();

    // Struktura: Vežbe (objavljen „Uputstvo”, nacrt „Skica”); u korenu objavljen „Plan rada” i povučen „Zadaci”.
    // Na ekranu su na početku 1 = Vežbe i 2 = Plan rada.
    private static async Task<(bool Success, string Output)> RunFormAsync(
        string userInput,
        Guid? userId = null,
        Guid? offeringId = null,
        Func<InMemoryMaterialRepository, Material, TextReader>? createInput = null)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var store = new InMemoryMaterialStore();
        var folders = new InMemoryMaterialFolderRepository(store);
        await folders.AddAsync(folder);

        var materials = new InMemoryMaterialRepository(store);
        var plan = new Material(Guid.NewGuid(), OfferingId, "Plan rada", "Opis plana");
        plan.Publish();
        await materials.AddAsync(plan);
        var tasks = new Material(Guid.NewGuid(), OfferingId, "Zadaci", "");
        tasks.Publish();
        tasks.Withdraw();
        await materials.AddAsync(tasks);
        var guide = new Material(Guid.NewGuid(), OfferingId, "Uputstvo", "Opis uputstva", folder.Id);
        guide.Publish();
        await materials.AddAsync(guide);
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Skica", "", folder.Id));

        var memberships = new InMemoryMembershipReader(
        [
            new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true),
            new OfferingMembership(StudentId, EmptyOfferingId, MembershipKind.Student, true)
        ]);

        var output = new StringWriter();
        var detailsView = new MaterialDetailsView(
            new GetMaterialDetailsHandler(
                materials,
                new InMemoryMaterialExternalLinkRepository(),
                new InMemoryMaterialAttachmentRepository(),
                memberships),
            output);
        var form = new StudentMaterialStructureForm(
            new GetMaterialStructureForStudentHandler(materials, folders, memberships),
            detailsView,
            createInput is null ? new StringReader(userInput) : createInput(materials, plan),
            output);

        var result = await form.RunAsync(userId ?? StudentId, offeringId ?? OfferingId);
        return (result.IsSuccess, output.ToString());
    }

    // Pozitivno ponašanje

    [Test]
    public async Task RunAsync_ShowsClosedFoldersAndNumberedPublishedMaterials()
    {
        var (success, output) = await RunFormAsync("\n");

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.True);
            Assert.That(output, Does.Contain("  1. [+] Vežbe"));
            Assert.That(output, Does.Contain("  2. Plan rada"));
            Assert.That(output, Does.Not.Contain("Uputstvo"));
            Assert.That(output, Does.Not.Contain("Zadaci"));
        });
    }

    [Test]
    public async Task RunAsync_ChoosingMaterialInRoot_ShowsItsDetails()
    {
        var (_, output) = await RunFormAsync("2\n\n");

        Assert.That(output, Does.Contain("Opis: Opis plana"));
    }

    [Test]
    public async Task RunAsync_OpenFolderAndChooseMaterial_ShowsItsDetails()
    {
        var (_, output) = await RunFormAsync("1\n2\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("  1. [-] Vežbe"));
            Assert.That(output, Does.Contain("      2. Uputstvo"));
            Assert.That(output, Does.Contain("Opis: Opis uputstva"));
            Assert.That(output, Does.Not.Contain("Skica"));
        });
    }

    [Test]
    public async Task RunAsync_ChoosingOpenFolderAgain_ClosesIt()
    {
        var (_, output) = await RunFormAsync("1\n1\n\n");

        var lastScreen = output[output.LastIndexOf("Struktura materijala:", StringComparison.Ordinal)..];
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Uputstvo"));
            Assert.That(lastScreen, Does.Contain("  1. [+] Vežbe"));
            Assert.That(lastScreen, Does.Not.Contain("Uputstvo"));
        });
    }

    // Materijal se povlači dok je student na ekranu sa strukturom, pa ga zatim bira.
    [Test]
    public async Task RunAsync_MaterialWithdrawnMeanwhile_IsNotShownAfterReload()
    {
        var (success, output) = await RunFormAsync(string.Empty, createInput: (materials, plan) =>
        {
            var input = new Mock<TextReader>();
            var reads = 0;
            input.Setup(r => r.ReadLine()).Returns(() =>
            {
                if (++reads > 1)
                    return string.Empty;

                plan.Withdraw();
                materials.UpdateAsync(plan).GetAwaiter().GetResult();
                return "2";
            });
            return input.Object;
        });

        var lastScreen = output[output.LastIndexOf("Struktura materijala:", StringComparison.Ordinal)..];
        Assert.Multiple(() =>
        {
            Assert.That(success, Is.True);
            Assert.That(output, Does.Contain("Materijal nije dostupan: ne postoji ili nije objavljen."));
            Assert.That(output, Does.Not.Contain("Opis plana"));
            Assert.That(lastScreen, Does.Contain("Vežbe"));
            Assert.That(lastScreen, Does.Not.Contain("Plan rada"));
        });
    }

    // Negativno ponašanje

    [TestCase("0")]
    [TestCase("3")]
    [TestCase("abc")]
    public async Task RunAsync_InvalidChoice_ShowsMessageAndContinues(string choice)
    {
        var (success, output) = await RunFormAsync($"{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.True);
            Assert.That(output, Does.Contain("Neispravan izbor."));
        });
    }

    [Test]
    public async Task RunAsync_UserNotEnrolled_ShowsOnlyReason()
    {
        var (success, output) = await RunFormAsync("\n", userId: Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(output, Does.Contain("Struktura materijala nije dostupna:"));
            Assert.That(output, Does.Not.Contain("Vežbe"));
        });
    }

    // Granični slučaj

    [Test]
    public async Task RunAsync_OfferingWithoutContent_ShowsEmptyState()
    {
        var (success, output) = await RunFormAsync("", offeringId: EmptyOfferingId);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.True);
            Assert.That(output, Does.Contain(StudentMaterialStructureForm.EmptyStateMessage));
        });
    }
}
