using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Application.Contributions;
using Domain.Models;
using Infrastructure.Contributions;
using Infrastructure.Demo;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-026 (pregled doprinosa): HTTP testovi bezbednosti nad pravim Api pipeline-om.
/// Pokrivaju primedbe recenzije: (1) bez sesije nema pristupa, (2) ID korisnika i uloga se ne uzimaju
/// iz zahteva, (3) student ne vidi tuđe doprinose, (4) nastavno osoblje vidi samo doprinose
/// izvođenja na kojima je angažovano. Tokeni su sintetički i prave se u testu.
/// </summary>
[TestFixture]
public sealed class ContributionEndpointsTests
{
    private const string AnyContributionUrl = "/contributions/00000000-0000-0000-0000-000000000001";

    // Isti ID-evi izvođenja kao u demo podacima: demo nastavnik je angažovan na ERS i OIB,
    // demo asistentkinja samo na OIB (sa ERS je uklonjena). Treće izvođenje nema nikoga od osoblja.
    private static readonly Guid ErsOfferingId = DemoContributions.ErsOfferingId;
    private static readonly Guid OibOfferingId = DemoContributions.OibOfferingId;
    private static readonly Guid UnrelatedOfferingId = ContributionIds.Of(700);

    private static readonly Guid StudentId = ContributionIds.Of(10);
    private static readonly Guid OtherStudentId = ContributionIds.Of(20);

    private WebApplicationFactory<Program> _factory = null!;
    private InMemorySessionReader _sessions = null!;
    private InMemoryAccountStatusReader _accounts = null!;
    private InMemoryContributionReader _contributions = null!;
    private InMemoryContributionOfferingReader _offerings = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        _sessions = _factory.Services.GetRequiredService<InMemorySessionReader>();
        _accounts = _factory.Services.GetRequiredService<InMemoryAccountStatusReader>();
        _contributions = _factory.Services.GetRequiredService<InMemoryContributionReader>();
        _offerings = _factory.Services.GetRequiredService<InMemoryContributionOfferingReader>();
    }

    [TearDown]
    public void TearDown()
    {
        _factory.Dispose();
    }

    // ---------- Bez sesije ----------

    [TestCase("GET", "/contributions")]
    [TestCase("GET", AnyContributionUrl)]
    public async Task BezSesije_Vraca401(string method, string url)
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        var response = await client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task NepoznatToken_Vraca401()
    {
        using var client = ClientWithToken(NewToken());

        var response = await client.GetAsync("/contributions");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task UserIdIUlogaUQueryStringu_BezSesije_Vraca401()
    {
        var contribution = AddContribution(StudentId, ErsOfferingId);
        using var client = _factory.CreateClient();

        var list = await client.GetAsync($"/contributions?userId={StudentId}&role=Teacher");
        var details = await client.GetAsync($"/contributions/{contribution.Id}?userId={StudentId}&role=Teacher");

        Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(details.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task SamoDemoZaglavlje_BezSesije_Vraca401()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-UserId", DemoData.DemoTeacherId.ToString());

        var response = await client.GetAsync("/contributions");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    // ---------- Student ----------

    [Test]
    public async Task Student_Lista_SadrziSamoSopstveneDoprinose()
    {
        var own = AddContribution(StudentId, ErsOfferingId);
        AddContribution(OtherStudentId, ErsOfferingId);
        using var client = ClientWithToken(StartSession(StudentId));

        var response = await client.GetAsync("/contributions");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var items = await response.Content.ReadFromJsonAsync<List<ContributionSummaryDto>>();
        Assert.That(items!.Select(item => item.Id), Is.EqualTo(new[] { own.Id }));
    }

    [Test]
    public async Task Student_OtvaraSopstveniDoprinos_Vraca200()
    {
        var own = AddContribution(StudentId, ErsOfferingId, "Moj opis");
        using var client = ClientWithToken(StartSession(StudentId));

        var response = await client.GetAsync($"/contributions/{own.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var details = await response.Content.ReadFromJsonAsync<ContributionDetailsDto>();
        Assert.That(details!.Id, Is.EqualTo(own.Id));
        Assert.That(details.CurrentRevision.Description, Is.EqualTo("Moj opis"));
    }

    [Test]
    public async Task Student_OtvaraTudjiDoprinos_Vraca404()
    {
        var foreign = AddContribution(OtherStudentId, ErsOfferingId);
        using var client = ClientWithToken(StartSession(StudentId));

        var response = await client.GetAsync($"/contributions/{foreign.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Student_TudjiINepostojeciDoprinos_ImajuIstiOdgovor()
    {
        var foreign = AddContribution(OtherStudentId, ErsOfferingId);
        using var client = ClientWithToken(StartSession(StudentId));

        var forbidden = await client.GetAsync($"/contributions/{foreign.Id}");
        var missing = await client.GetAsync($"/contributions/{Guid.NewGuid()}");

        Assert.That(forbidden.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(missing.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await forbidden.Content.ReadAsStringAsync(), Is.EqualTo(await missing.Content.ReadAsStringAsync()));
    }

    [Test]
    public async Task Student_LazniIdIUlogaNastavnikaUQueryStringu_SeIgnorisu()
    {
        var own = AddContribution(StudentId, ErsOfferingId);
        var foreign = AddContribution(OtherStudentId, ErsOfferingId);
        using var client = ClientWithToken(StartSession(StudentId));

        var list = await client.GetAsync($"/contributions?userId={OtherStudentId}&studentId={OtherStudentId}&role=Teacher");
        var details = await client.GetAsync($"/contributions/{foreign.Id}?userId={OtherStudentId}&role=Teacher");

        Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var items = await list.Content.ReadFromJsonAsync<List<ContributionSummaryDto>>();
        Assert.That(items!.Select(item => item.Id), Is.EqualTo(new[] { own.Id }));
        Assert.That(details.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Student_LazanIdIUlogaUZaglavljima_SeIgnorisu()
    {
        var own = AddContribution(StudentId, ErsOfferingId);
        var foreign = AddContribution(OtherStudentId, ErsOfferingId);
        using var client = ClientWithToken(StartSession(StudentId));
        client.DefaultRequestHeaders.Add("X-User-Id", OtherStudentId.ToString());
        client.DefaultRequestHeaders.Add("X-Demo-UserId", DemoData.DemoTeacherId.ToString());
        client.DefaultRequestHeaders.Add("X-Role", "Teacher");

        var list = await client.GetAsync("/contributions");
        var details = await client.GetAsync($"/contributions/{foreign.Id}");

        var items = await list.Content.ReadFromJsonAsync<List<ContributionSummaryDto>>();
        Assert.That(items!.Select(item => item.Id), Is.EqualTo(new[] { own.Id }));
        Assert.That(details.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // ---------- Nastavno osoblje ----------

    [Test]
    public async Task Nastavnik_Lista_SadrziSamoDoprinoseIzvodjenjaNaKojimaJeAngazovan()
    {
        var onErs = AddContribution(StudentId, ErsOfferingId);
        var onOib = AddContribution(OtherStudentId, OibOfferingId);
        var unrelated = AddContribution(StudentId, UnrelatedOfferingId);
        using var client = ClientWithToken(StartTeacherSession());

        var response = await client.GetAsync("/contributions");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var ids = (await response.Content.ReadFromJsonAsync<List<ContributionSummaryDto>>())!.Select(item => item.Id).ToList();
        Assert.That(ids, Does.Contain(onErs.Id));
        Assert.That(ids, Does.Contain(onOib.Id));
        Assert.That(ids, Does.Not.Contain(unrelated.Id));
    }

    [Test]
    public async Task Nastavnik_OtvaraTudjiDoprinosSvogIzvodjenja_Vraca200()
    {
        var foreign = AddContribution(StudentId, ErsOfferingId);
        using var client = ClientWithToken(StartTeacherSession());

        var response = await client.GetAsync($"/contributions/{foreign.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var details = await response.Content.ReadFromJsonAsync<ContributionDetailsDto>();
        Assert.That(details!.Id, Is.EqualTo(foreign.Id));
    }

    [Test]
    public async Task Nastavnik_OtvaraDoprinosIzvodjenjaNaKomeNijeAngazovan_Vraca404()
    {
        var unrelated = AddContribution(StudentId, UnrelatedOfferingId);
        using var client = ClientWithToken(StartTeacherSession());

        var response = await client.GetAsync($"/contributions/{unrelated.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Nastavnik_DoprinosBezPoznatogIzvodjenja_Vraca404()
    {
        var withoutOffering = new Contribution(Guid.NewGuid(), StudentId, Guid.NewGuid(), "Opis", Array.Empty<Evidence>());
        _contributions.Add(withoutOffering);
        using var client = ClientWithToken(StartTeacherSession());

        var response = await client.GetAsync($"/contributions/{withoutOffering.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Asistentkinja_SamoNaOib_VidiOibAliNeIErs()
    {
        var onErs = AddContribution(StudentId, ErsOfferingId);
        var onOib = AddContribution(StudentId, OibOfferingId);
        using var client = ClientWithToken(StartAssistantSession());

        var list = await client.GetAsync("/contributions");
        var oibDetails = await client.GetAsync($"/contributions/{onOib.Id}");
        var ersDetails = await client.GetAsync($"/contributions/{onErs.Id}");

        var ids = (await list.Content.ReadFromJsonAsync<List<ContributionSummaryDto>>())!.Select(item => item.Id).ToList();
        Assert.That(ids, Does.Contain(onOib.Id));
        Assert.That(ids, Does.Not.Contain(onErs.Id));
        Assert.That(oibDetails.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(ersDetails.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // ---------- Pomoćne metode ----------

    private Contribution AddContribution(Guid authorId, Guid offeringId, string description = "Opis")
    {
        var taskId = Guid.NewGuid();
        _offerings.Link(taskId, offeringId);
        var contribution = new Contribution(taskId, authorId, Guid.NewGuid(), description, Array.Empty<Evidence>());
        _contributions.Add(contribution);
        return contribution;
    }

    private string StartSession(Guid userId)
    {
        var token = NewToken();
        _accounts.Activate(userId);
        _sessions.Register(token, userId);
        return token;
    }

    private string StartTeacherSession() => DemoSession.StartForDemoTeacher(_sessions, _accounts);

    private string StartAssistantSession() => DemoSession.StartForDemoAssistant(_sessions, _accounts);

    private HttpClient ClientWithToken(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
}
