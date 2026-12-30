using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Api.Authentication;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-009: HTTP ugovor endpointa za materijale i priloge (statusi i telo odgovora),
/// preko celog API-ja sa demo prijavom tima ST-006 (zaglavlje X-Demo-UserId).
/// Provera osoblja (ST-005) i skladište datoteka zamenjeni su testnim adapterima.
/// </summary>
[TestFixture]
public sealed class MaterialEndpointsApiTests
{
    private static readonly Guid TeacherId = Guid.Parse("7e7e7e7e-0000-0000-0000-000000000001");
    private static readonly Guid OtherUserId = Guid.Parse("7e7e7e7e-0000-0000-0000-000000000002");
    private static readonly Guid OfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000001");
    private static readonly Guid OtherOfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000002");

    private string _storageRoot = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _storageRoot = Path.Combine(Path.GetTempPath(), "studium-api-tests-" + Guid.NewGuid().ToString("N"));
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IOfferingStaffChecker>(
                    new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));
                services.AddSingleton<IAttachmentFileStorage>(
                    new LocalDiskAttachmentFileStorage(_storageRoot));
            }));
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        if (Directory.Exists(_storageRoot))
            Directory.Delete(_storageRoot, recursive: true);
    }

    private HttpRequestMessage Request(HttpMethod method, string url, Guid? userId, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, url) { Content = content };
        if (userId is not null)
            request.Headers.Add(DemoAuthHandler.UserHeader, userId.Value.ToString());
        return request;
    }

    private Task<HttpResponseMessage> CreateMaterialAsync(Guid? userId, Guid offeringId, string? name) =>
        _client.SendAsync(Request(
            HttpMethod.Post, $"/offerings/{offeringId}/materials", userId,
            JsonContent.Create(new { name, description = "Opis" })));

    private async Task<Guid> CreateMaterialAsTeacherAsync()
    {
        var response = await CreateMaterialAsync(TeacherId, OfferingId, "Predavanje 1");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var body = await ReadJsonAsync(response);
        return body.RootElement.GetProperty("id").GetGuid();
    }

    private static MultipartFormDataContent Files(params (string Name, string Text)[] files)
    {
        var content = new MultipartFormDataContent();
        foreach (var (name, text) in files)
        {
            var part = new ByteArrayContent(Encoding.UTF8.GetBytes(text));
            part.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            content.Add(part, "files", name);
        }
        return content;
    }

    private Task<HttpResponseMessage> UploadAsync(Guid? userId, Guid materialId, MultipartFormDataContent content) =>
        _client.SendAsync(Request(HttpMethod.Post, $"/materials/{materialId}/attachments", userId, content));

    private Task<HttpResponseMessage> RemoveAsync(Guid? userId, Guid materialId, Guid attachmentId) =>
        _client.SendAsync(Request(
            HttpMethod.Delete, $"/materials/{materialId}/attachments/{attachmentId}", userId));

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());

    private static async Task<string> ValidationErrorAsync(HttpResponseMessage response, string key)
    {
        using var body = await ReadJsonAsync(response);
        return body.RootElement.GetProperty("errors").GetProperty(key)[0].GetString()!;
    }

    // Kreiranje materijala: POST /offerings/{offeringId}/materials

    [Test]
    public async Task CreateMaterial_WithoutUser_Returns401()
    {
        var response = await CreateMaterialAsync(null, OfferingId, "Predavanje 1");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task CreateMaterial_UserNotStaffOfOffering_Returns403()
    {
        var response = await CreateMaterialAsync(TeacherId, OtherOfferingId, "Predavanje 1");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using var body = await ReadJsonAsync(response);
        Assert.That(body.RootElement.GetProperty("detail").GetString(),
            Is.EqualTo("Samo nastavno osoblje izvođenja može kreirati materijal."));
    }

    [TestCase("   ")]
    [TestCase(null)]
    public async Task CreateMaterial_EmptyOrNullName_Returns400WithCleanMessageUnderName(string? name)
    {
        var response = await CreateMaterialAsync(TeacherId, OfferingId, name);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await ValidationErrorAsync(response, "name"), Is.EqualTo("Naziv materijala je obavezan."));
    }

    private static IEnumerable<object> BodiesWithoutDescription() =>
        [new { name = "Zadaci", description = (string?)null }, new { name = "Zadaci" }];

    // Opis nije obavezan: null iz JSON-a ili izostavljeno polje je materijal bez opisa, a ne greška servera.
    [TestCaseSource(nameof(BodiesWithoutDescription))]
    public async Task CreateMaterial_NullOrMissingDescription_Returns201WithEmptyDescriptionInRoot(object body)
    {
        var response = await _client.SendAsync(Request(
            HttpMethod.Post, $"/offerings/{OfferingId}/materials", TeacherId, JsonContent.Create(body)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var saved = await _factory.Services.GetRequiredService<IMaterialRepository>().ListByOfferingAsync(OfferingId);
        Assert.Multiple(() =>
        {
            Assert.That(saved.Value.Single().Description, Is.Empty);
            Assert.That(saved.Value.Single().FolderId, Is.EqualTo(MaterialFolder.RootId));
        });
    }

    // null nije oznaka korena: koren je izostavljeno polje ili MaterialFolder.RootId.
    [Test]
    public async Task CreateMaterial_NullFolderId_Returns400AndSavesNothing()
    {
        var response = await _client.SendAsync(Request(
            HttpMethod.Post, $"/offerings/{OfferingId}/materials", TeacherId,
            JsonContent.Create(new { name = "Zadaci", folderId = (Guid?)null })));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var saved = await _factory.Services.GetRequiredService<IMaterialRepository>().ListByOfferingAsync(OfferingId);
        Assert.That(saved.Value, Is.Empty);
    }

    // ST-010, US-05: opciona fascikla materijala
    private async Task<(HttpStatusCode Status, IReadOnlyList<Material> Saved, Guid FolderId)> CreateInFolderAsync(
        Guid folderOfferingId)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), folderOfferingId, MaterialFolder.RootId, "Vežbe", 0);
        await _factory.Services.GetRequiredService<IMaterialFolderRepository>().AddAsync(folder);

        var response = await _client.SendAsync(Request(
            HttpMethod.Post, $"/offerings/{OfferingId}/materials", TeacherId,
            JsonContent.Create(new { name = "Zadaci", folderId = folder.Id })));

        var saved = await _factory.Services.GetRequiredService<IMaterialRepository>().ListByOfferingAsync(OfferingId);
        return (response.StatusCode, saved.Value, folder.Id);
    }

    [Test]
    public async Task CreateMaterial_FolderOfSameOffering_Returns201AndSavesFolder()
    {
        var (status, saved, folderId) = await CreateInFolderAsync(OfferingId);

        Assert.That(status, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(saved.Single().FolderId, Is.EqualTo(folderId));
    }

    [Test]
    public async Task CreateMaterial_FolderOfOtherOffering_Returns404AndSavesNothing()
    {
        var (status, saved, _) = await CreateInFolderAsync(OtherOfferingId);

        Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(saved, Is.Empty);
    }

    [Test]
    public async Task CreateMaterial_Staff_Returns201WithDraftAndLocation()
    {
        var response = await CreateMaterialAsync(TeacherId, OfferingId, "Predavanje 1");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var body = await ReadJsonAsync(response);
        var id = body.RootElement.GetProperty("id").GetGuid();
        Assert.Multiple(() =>
        {
            Assert.That(body.RootElement.GetProperty("publicationState").GetString(), Is.EqualTo("Draft"));
            Assert.That(response.Headers.Location!.ToString(), Is.EqualTo($"/offerings/{OfferingId}/materials/{id}"));
        });
    }

    // Otpremanje: POST /materials/{materialId}/attachments

    [Test]
    public async Task Upload_WithoutUser_Returns401()
    {
        var materialId = await CreateMaterialAsTeacherAsync();

        var response = await UploadAsync(null, materialId, Files(("a.pdf", "x")));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Upload_UnknownMaterial_Returns404()
    {
        var response = await UploadAsync(TeacherId, Guid.NewGuid(), Files(("a.pdf", "x")));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Upload_UserNotStaff_Returns403()
    {
        var materialId = await CreateMaterialAsTeacherAsync();

        var response = await UploadAsync(OtherUserId, materialId, Files(("a.pdf", "x")));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Upload_UnsupportedType_Returns400UnderFiles()
    {
        var materialId = await CreateMaterialAsTeacherAsync();

        var response = await UploadAsync(TeacherId, materialId, Files(("a.pdf", "x"), ("program.exe", "y")));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await ValidationErrorAsync(response, "files"),
            Does.StartWith("Datoteka 'program.exe' nije priložena: tip datoteke nije dozvoljen."));
    }

    [Test]
    public async Task Upload_NoFiles_Returns400WithCleanMessageUnderFiles()
    {
        var materialId = await CreateMaterialAsTeacherAsync();
        var content = new MultipartFormDataContent { { new StringContent("x"), "napomena" } };

        var response = await UploadAsync(TeacherId, materialId, content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await ValidationErrorAsync(response, "files"),
            Is.EqualTo("Potrebno je poslati bar jednu datoteku."));
    }

    [Test]
    public async Task Upload_Staff_Returns201WithResultPerFile()
    {
        var materialId = await CreateMaterialAsTeacherAsync();

        var response = await UploadAsync(TeacherId, materialId, Files(("1.pdf", "a"), ("2.pdf", "bb")));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var body = await ReadJsonAsync(response);
        var results = body.RootElement.EnumerateArray().ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(results.Select(r => r.GetProperty("originalFileName").GetString()),
                Is.EqualTo(new[] { "1.pdf", "2.pdf" }));
            Assert.That(results.All(r => r.GetProperty("saved").GetBoolean()), Is.True);
            Assert.That(results[1].GetProperty("attachment").GetProperty("sizeInBytes").GetInt64(), Is.EqualTo(2));
        });
    }

    // Nesačuvana datoteka u JSON-u ima prazan prilog, a ne null (ADR-0005); ishod se čita iz "saved".
    [Test]
    public async Task Upload_StorageFails_Returns200WithEmptyAttachmentInsteadOfNull()
    {
        var storage = new Mock<IAttachmentFileStorage>();
        storage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<string>.Failure(
                "prilog.cuvanje_neuspesno", "Disk je pun.", string.Empty));
        await using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(storage.Object)));
        using var client = factory.CreateClient();
        var material = new Material(Guid.NewGuid(), OfferingId, "Predavanje 1", string.Empty);
        await factory.Services.GetRequiredService<IMaterialRepository>().AddAsync(material);

        var response = await client.SendAsync(Request(
            HttpMethod.Post, $"/materials/{material.Id}/attachments", TeacherId, Files(("a.pdf", "x"))));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var body = await ReadJsonAsync(response);
        var result = body.RootElement.EnumerateArray().Single();
        var attachment = result.GetProperty("attachment");
        Assert.That(attachment.ValueKind, Is.EqualTo(JsonValueKind.Object));
        Assert.Multiple(() =>
        {
            Assert.That(result.GetProperty("saved").GetBoolean(), Is.False);
            Assert.That(result.GetProperty("originalFileName").GetString(), Is.EqualTo("a.pdf"));
            Assert.That(attachment.GetProperty("id").GetGuid(), Is.EqualTo(Guid.Empty));
            Assert.That(attachment.GetProperty("originalFileName").GetString(), Is.Empty);
            Assert.That(attachment.GetProperty("contentType").GetString(), Is.Empty);
            Assert.That(attachment.GetProperty("sizeInBytes").GetInt64(), Is.Zero);
        });
    }

    // Uklanjanje: DELETE /materials/{materialId}/attachments/{attachmentId}

    private async Task<(Guid MaterialId, Guid AttachmentId)> UploadOneAsTeacherAsync()
    {
        var materialId = await CreateMaterialAsTeacherAsync();
        var response = await UploadAsync(TeacherId, materialId, Files(("a.pdf", "x")));
        using var body = await ReadJsonAsync(response);
        var attachmentId = body.RootElement[0].GetProperty("attachment").GetProperty("id").GetGuid();
        return (materialId, attachmentId);
    }

    [Test]
    public async Task Remove_WithoutUser_Returns401()
    {
        var (materialId, attachmentId) = await UploadOneAsTeacherAsync();

        var response = await RemoveAsync(null, materialId, attachmentId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Remove_UserNotStaff_Returns403()
    {
        var (materialId, attachmentId) = await UploadOneAsTeacherAsync();

        var response = await RemoveAsync(OtherUserId, materialId, attachmentId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Remove_Staff_Returns204ThenSecondRemoveReturns404()
    {
        var (materialId, attachmentId) = await UploadOneAsTeacherAsync();

        var first = await RemoveAsync(TeacherId, materialId, attachmentId);
        var second = await RemoveAsync(TeacherId, materialId, attachmentId);

        Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(Directory.GetFiles(_storageRoot), Is.Empty);
    }

    [Test]
    public async Task Remove_UnknownMaterial_Returns404()
    {
        var response = await RemoveAsync(TeacherId, Guid.NewGuid(), Guid.NewGuid());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // Uklanjanje veze: DELETE /materials/{materialId}/links/{linkId} (US-07)

    // HTTP endpoint za dodavanje veze još ne postoji, pa se veza upisuje direktno u repozitorijum API-ja.
    private async Task<(Guid MaterialId, Guid LinkId)> AddLinkAsTeacherAsync()
    {
        var materialId = await CreateMaterialAsTeacherAsync();
        var links = _factory.Services.GetRequiredService<IMaterialExternalLinkRepository>();
        var link = new MaterialExternalLink(Guid.NewGuid(), materialId, "https://example.org/video");
        await links.AddAsync(link);
        return (materialId, link.Id);
    }

    private Task<HttpResponseMessage> RemoveLinkAsync(Guid? userId, Guid materialId, Guid linkId) =>
        _client.SendAsync(Request(HttpMethod.Delete, $"/materials/{materialId}/links/{linkId}", userId));

    [Test]
    public async Task RemoveLink_WithoutUser_Returns401()
    {
        var (materialId, linkId) = await AddLinkAsTeacherAsync();

        var response = await RemoveLinkAsync(null, materialId, linkId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task RemoveLink_UserNotStaff_Returns403AndLinkStays()
    {
        var (materialId, linkId) = await AddLinkAsTeacherAsync();

        var response = await RemoveLinkAsync(OtherUserId, materialId, linkId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var links = _factory.Services.GetRequiredService<IMaterialExternalLinkRepository>();
        Assert.That((await links.GetByIdAsync(linkId)).IsSuccess, Is.True);
    }

    [Test]
    public async Task RemoveLink_Staff_Returns204ThenSecondRemoveReturns404()
    {
        var (materialId, linkId) = await AddLinkAsTeacherAsync();

        var first = await RemoveLinkAsync(TeacherId, materialId, linkId);
        var second = await RemoveLinkAsync(TeacherId, materialId, linkId);

        Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task RemoveLink_UnknownMaterial_Returns404()
    {
        var response = await RemoveLinkAsync(TeacherId, Guid.NewGuid(), Guid.NewGuid());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
