using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Application.Access;
using Application.Engagements;
using Application.Materials;
using Domain.Courses;
using Domain.Materials;
using Domain.Offerings;
using Domain.Staff;
using Infrastructure.Access;
using Infrastructure.Engagements;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-010, US-07: upisan student, osoblje drugog izvođenja i uklonjen saradnik ne mogu da promene
/// strukturu ni direktnim pozivom. Svako odbijanje je 403 sa razlogom, a struktura ostaje ista.
/// Provera osoblja je ona iz API-ja; zamenjeni su samo podaci o angažovanju i članstvu.
/// </summary>
[TestFixture]
public sealed class MaterialStructureDeniedChangeApiTests
{
    private static readonly Guid CourseId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();

    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid OtherOfferingTeacherId = Guid.NewGuid();
    private static readonly Guid RemovedAssistantId = Guid.NewGuid();

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private MaterialFolder _lectures = null!;
    private MaterialFolder _emptyFolder = null!;
    private Material _material = null!;
    private Material _secondMaterial = null!;

    [SetUp]
    public async Task SetUp()
    {
        // Izvođenja su iz istog predmeta, da se vidi da se pravo ne prenosi na drugu akademsku godinu.
        var engagements = new InMemoryStaffOfferingsReader(
            [new Course(CourseId, "ERS", "Elementi razvoja softvera")],
            [
                new Offering(OfferingId, CourseId, "2026/27"),
                new Offering(OtherOfferingId, CourseId, "2025/26")
            ],
            [
                new TeachingAssignment(Guid.NewGuid(), OfferingId, TeacherId, Responsibility.ResponsibleTeacher),
                new TeachingAssignment(Guid.NewGuid(), OtherOfferingId, OtherOfferingTeacherId, Responsibility.ResponsibleTeacher),
                new TeachingAssignment(Guid.NewGuid(), OfferingId, RemovedAssistantId, Responsibility.Assistant, TeacherId, DateTimeOffset.UtcNow)
            ]);
        var memberships = new InMemoryMembershipReader(
            [new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true)]);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IStaffOfferingsReader>(engagements);
                services.AddSingleton<IMembershipReader>(memberships);
            }));
        _client = _factory.CreateClient();

        // Oba materijala su u jednoj fascikli, a druga je prazna, pa bi nastavniku uspela svaka operacija.
        _lectures = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        _emptyFolder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 1);
        _material = new Material(Guid.NewGuid(), OfferingId, "Skripta", "", _lectures.Id);
        _material.Publish();
        _secondMaterial = new Material(Guid.NewGuid(), OfferingId, "Primeri", "", _lectures.Id);
        _secondMaterial.Publish();

        var folders = _factory.Services.GetRequiredService<IMaterialFolderRepository>();
        await folders.AddAsync(_lectures);
        await folders.AddAsync(_emptyFolder);
        var materials = _factory.Services.GetRequiredService<IMaterialRepository>();
        await materials.AddAsync(_material);
        await materials.AddAsync(_secondMaterial);
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static IEnumerable<TestCaseData> DeniedUsers()
    {
        yield return new TestCaseData(StudentId).SetArgDisplayNames("upisan student");
        yield return new TestCaseData(OtherOfferingTeacherId).SetArgDisplayNames("nastavnik drugog izvođenja");
        yield return new TestCaseData(RemovedAssistantId).SetArgDisplayNames("uklonjen saradnik");
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, Guid userId)
    {
        request.Headers.Add(DemoAuthHandler.UserHeader, userId.ToString());
        return await _client.SendAsync(request);
    }

    private HttpRequestMessage CreateRequest() =>
        new(HttpMethod.Post, $"/offerings/{OfferingId}/material-folders")
        {
            Content = JsonContent.Create(new { name = "Ispiti" })
        };

    private HttpRequestMessage RenameRequest() =>
        new(HttpMethod.Put, $"/material-folders/{_lectures.Id}/name")
        {
            Content = JsonContent.Create(new { name = "Ispiti" })
        };

    private HttpRequestMessage MoveRequest() => MoveRequest(_material);

    private HttpRequestMessage MoveRequest(Material material) =>
        new(HttpMethod.Put, $"/materials/{material.Id}/folder")
        {
            Content = JsonContent.Create(new { folderId = _emptyFolder.Id })
        };

    // „Vežbe” su druge, a „Predavanja” prva fascikla, pa nijedno pomeranje nije na granici nivoa.
    private HttpRequestMessage MoveUpRequest() =>
        new(HttpMethod.Post, $"/material-folders/{_emptyFolder.Id}/move-up");

    private HttpRequestMessage MoveDownRequest() =>
        new(HttpMethod.Post, $"/material-folders/{_lectures.Id}/move-down");

    // Isto za materijale: „Skripta” je prva, a „Primeri” drugi u fascikli.
    private HttpRequestMessage MoveMaterialUpRequest() =>
        new(HttpMethod.Post, $"/materials/{_secondMaterial.Id}/move-up");

    private HttpRequestMessage MoveMaterialDownRequest() =>
        new(HttpMethod.Post, $"/materials/{_material.Id}/move-down");

    private HttpRequestMessage RemoveRequest() =>
        new(HttpMethod.Delete, $"/material-folders/{_emptyFolder.Id}");

    // Cela struktura kako je vidi nastavnik: fascikle, nazivi, redosled i materijali.
    private async Task<string> StructureAsync()
    {
        var response = await SendAsync(
            new HttpRequestMessage(HttpMethod.Get, $"/offerings/{OfferingId}/material-folders"), TeacherId);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return await response.Content.ReadAsStringAsync();
    }

    private async Task AssertDeniedAsync(HttpRequestMessage request, Guid userId, string reason)
    {
        var before = await StructureAsync();

        var response = await SendAsync(request, userId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.GetProperty("detail").GetString(), Is.EqualTo(reason));
        Assert.That(await StructureAsync(), Is.EqualTo(before));
    }

    [TestCaseSource(nameof(DeniedUsers))]
    public Task CreateFolder_Denied_Returns403AndStructureStaysSame(Guid userId) =>
        AssertDeniedAsync(CreateRequest(), userId, "Samo nastavno osoblje izvođenja može kreirati fasciklu.");

    [TestCaseSource(nameof(DeniedUsers))]
    public Task RenameFolder_Denied_Returns403AndStructureStaysSame(Guid userId) =>
        AssertDeniedAsync(RenameRequest(), userId, "Samo nastavno osoblje izvođenja može preimenovati fasciklu.");

    [TestCaseSource(nameof(DeniedUsers))]
    public Task MoveMaterial_Denied_Returns403AndStructureStaysSame(Guid userId) =>
        AssertDeniedAsync(MoveRequest(), userId, "Samo nastavno osoblje izvođenja može premestiti materijal.");

    [TestCaseSource(nameof(DeniedUsers))]
    public Task MoveFolderUp_Denied_Returns403AndStructureStaysSame(Guid userId) =>
        AssertDeniedAsync(MoveUpRequest(), userId, "Samo nastavno osoblje izvođenja može menjati redosled fascikli.");

    [TestCaseSource(nameof(DeniedUsers))]
    public Task MoveFolderDown_Denied_Returns403AndStructureStaysSame(Guid userId) =>
        AssertDeniedAsync(MoveDownRequest(), userId, "Samo nastavno osoblje izvođenja može menjati redosled fascikli.");

    [TestCaseSource(nameof(DeniedUsers))]
    public Task MoveMaterialUp_Denied_Returns403AndStructureStaysSame(Guid userId) =>
        AssertDeniedAsync(MoveMaterialUpRequest(), userId, "Samo nastavno osoblje izvođenja može menjati redosled materijala.");

    [TestCaseSource(nameof(DeniedUsers))]
    public Task MoveMaterialDown_Denied_Returns403AndStructureStaysSame(Guid userId) =>
        AssertDeniedAsync(MoveMaterialDownRequest(), userId, "Samo nastavno osoblje izvođenja može menjati redosled materijala.");

    [TestCaseSource(nameof(DeniedUsers))]
    public Task RemoveFolder_Denied_Returns403AndStructureStaysSame(Guid userId) =>
        AssertDeniedAsync(RemoveRequest(), userId, "Samo nastavno osoblje izvođenja može ukloniti fasciklu.");

    // Student zaista ima pristup izvođenju, pa ga gore ne odbija članstvo, nego to što nije osoblje.
    [Test]
    public async Task EnrolledStudent_CanReadButNotChangeStructure()
    {
        var response = await SendAsync(
            new HttpRequestMessage(HttpMethod.Get, $"/offerings/{OfferingId}/material-structure"), StudentId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await AssertDeniedAsync(CreateRequest(), StudentId, "Samo nastavno osoblje izvođenja može kreirati fasciklu.");
    }

    // Isti zahtevi uspevaju nastavniku, pa odbijanja gore zavise samo od toga ko ih šalje.
    [Test]
    public async Task Teacher_SameRequestsSucceed()
    {
        // Pomeranje gore vraća redosled posle pomeranja dole, pa oba zahteva uspevaju.
        var moveDown = await SendAsync(MoveDownRequest(), TeacherId);
        var moveUp = await SendAsync(new HttpRequestMessage(HttpMethod.Post, $"/material-folders/{_lectures.Id}/move-up"), TeacherId);
        Assert.That(moveDown.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(moveUp.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        // Drugo pomeranje vraća početni redosled, pa nijedan zahtev nije na granici nivoa.
        var materialUp = await SendAsync(MoveMaterialUpRequest(), TeacherId);
        var materialDown = await SendAsync(
            new HttpRequestMessage(HttpMethod.Post, $"/materials/{_secondMaterial.Id}/move-down"), TeacherId);
        var materialDownAgain = await SendAsync(MoveMaterialDownRequest(), TeacherId);
        Assert.That(materialUp.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(materialDown.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(materialDownAgain.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var create = await SendAsync(CreateRequest(), TeacherId);
        var move = await SendAsync(MoveRequest(), TeacherId);
        var moveSecond = await SendAsync(MoveRequest(_secondMaterial), TeacherId);
        Assert.That(create.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(move.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(moveSecond.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        // Fascikla „Predavanja” je sada prazna, pa može da se preimenuje i ukloni.
        var rename = await SendAsync(
            new HttpRequestMessage(HttpMethod.Put, $"/material-folders/{_lectures.Id}/name")
            {
                Content = JsonContent.Create(new { name = "Stara predavanja" })
            },
            TeacherId);
        var remove = await SendAsync(
            new HttpRequestMessage(HttpMethod.Delete, $"/material-folders/{_lectures.Id}"), TeacherId);
        Assert.That(rename.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(remove.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }
}
