using System.Net;
using System.Net.Http.Json;
using System.Text;
using Api.Authentication;
using Application.Access;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Tests.Application;

namespace Tests.Api;

/// <summary>
/// ST-010, US-06: studenti i dalje mogu da otvore materijal kao i pre premeštanja.
/// Nastavnik premešta objavljen materijal preko PUT /materials/{materialId}/folder, a student
/// ga zatim vidi u listi (GET /offerings/{offeringId}/materials) i preuzima prilog na istoj adresi
/// (GET /materials/{materialId}/attachments/{attachmentId}), jer se identifikator ne menja.
/// </summary>
[TestFixture]
public sealed class MoveMaterialStudentAccessApiTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid OtherStudentId = Guid.NewGuid();
    private static readonly byte[] FileBytes = Encoding.UTF8.GetBytes("sadrzaj skripte");

    private WebApplicationFactory<Program> _factory = null!;
    private Material _published = null!;
    private Material _draft = null!;
    private MaterialAttachment _attachment = null!;
    private MaterialFolder _from = null!;
    private MaterialFolder _to = null!;

    [SetUp]
    public async Task SetUp()
    {
        var store = new InMemoryMaterialStore();
        var materials = new InMemoryMaterialRepository(store);
        var folders = new InMemoryMaterialFolderRepository(store);
        var attachments = new InMemoryMaterialAttachmentRepository();
        var storage = new DownloadMaterialAttachmentHandlerTests.InMemoryAttachmentFileStorage();

        _from = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        _to = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 1);
        await folders.AddAsync(_from);
        await folders.AddAsync(_to);

        _published = new Material(Guid.NewGuid(), OfferingId, "Vežbe 1", "Zadaci", _from.Id);
        _published.Publish();
        await materials.AddAsync(_published);
        var key = (await storage.SaveAsync(new MemoryStream(FileBytes))).Value;
        _attachment = new MaterialAttachment(
            Guid.NewGuid(), _published.Id, "skripta.pdf", "application/pdf", FileBytes.Length, key);
        await attachments.AddAsync(_attachment);

        _draft = new Material(Guid.NewGuid(), OfferingId, "Nacrt vežbi", string.Empty, _from.Id);
        await materials.AddAsync(_draft);

        // OtherStudentId je student nekog drugog izvođenja.
        var memberships = new InMemoryMembershipReader(
        [
            new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true),
            new OfferingMembership(OtherStudentId, Guid.NewGuid(), MembershipKind.Student, true)
        ]);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IMaterialRepository>(materials);
                services.AddSingleton<IMaterialFolderRepository>(folders);
                services.AddSingleton<IMaterialAttachmentRepository>(attachments);
                services.AddSingleton<IAttachmentFileStorage>(storage);
                services.AddSingleton<IMembershipReader>(memberships);
                services.AddSingleton<IOfferingStaffChecker>(
                    new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));
            }));
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    private HttpClient ClientFor(Guid userId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, userId.ToString());
        return client;
    }

    private async Task MoveAsync(Material material, Guid targetFolderId)
    {
        using var teacher = ClientFor(TeacherId);
        var response = await teacher.PutAsJsonAsync($"/materials/{material.Id}/folder", new { folderId = targetFolderId });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    private static string ListUrl => $"/offerings/{OfferingId}/materials";

    private string DownloadUrl => $"/materials/{_published.Id}/attachments/{_attachment.Id}";

    [Test]
    public async Task AfterMove_StudentStillSeesPublishedMaterialInList()
    {
        await MoveAsync(_published, _to.Id);
        using var student = ClientFor(StudentId);

        var response = await student.GetAsync(ListUrl);
        var body = await response.Content.ReadFromJsonAsync<StudentMaterialListItem[]>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body!.Select(m => m.Id), Is.EqualTo(new[] { _published.Id }));
            Assert.That(body![0].Name, Is.EqualTo("Vežbe 1"));
        });
    }

    // Adresa priloga se ne menja, pa ranije sačuvana veza ka prilogu i dalje radi.
    [Test]
    public async Task AfterMove_StudentDownloadsAttachmentOnSameAddress()
    {
        await MoveAsync(_published, _to.Id);
        using var student = ClientFor(StudentId);

        var response = await student.GetAsync(DownloadUrl);

        Assert.Multiple(async () =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentDisposition!.FileName, Is.EqualTo("skripta.pdf"));
            Assert.That(await response.Content.ReadAsByteArrayAsync(), Is.EqualTo(FileBytes));
        });
    }

    // Granični slučaj: i posle premeštanja u koren izvođenja student otvara materijal kao pre.
    [Test]
    public async Task AfterMoveToRoot_StudentStillSeesMaterialAndDownloadsAttachment()
    {
        await MoveAsync(_published, targetFolderId: MaterialFolder.RootId);
        using var student = ClientFor(StudentId);

        var list = await student.GetFromJsonAsync<StudentMaterialListItem[]>(ListUrl);
        var download = await student.GetAsync(DownloadUrl);

        Assert.Multiple(() =>
        {
            Assert.That(list!.Select(m => m.Id), Is.EqualTo(new[] { _published.Id }));
            Assert.That(download.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });
    }

    // Premeštanje ne otkriva nacrt: nacrt i posle premeštanja ostaje skriven od studenta.
    [Test]
    public async Task AfterMove_DraftIsStillHiddenFromStudent()
    {
        await MoveAsync(_draft, _to.Id);
        using var student = ClientFor(StudentId);

        var list = await student.GetFromJsonAsync<StudentMaterialListItem[]>(ListUrl);

        Assert.That(list!.Select(m => m.Id), Does.Not.Contain(_draft.Id));
    }

    // Premeštanje ne proširuje pristup: student drugog izvođenja i dalje je odbijen.
    [Test]
    public async Task AfterMove_StudentOfAnotherOfferingIsStillForbidden()
    {
        await MoveAsync(_published, _to.Id);
        using var other = ClientFor(OtherStudentId);

        var list = await other.GetAsync(ListUrl);
        var download = await other.GetAsync(DownloadUrl);

        Assert.Multiple(() =>
        {
            Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(download.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        });
    }
}
