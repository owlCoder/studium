using Application.Contributions;
using Domain.Models;
using Infrastructure.Contributions;
using NUnit.Framework;

namespace Tests;

[TestFixture]
public class ContributionQueriesTests
{
    private static readonly Guid Student = ContributionIds.Of(10);
    private static readonly Guid OtherStudent = ContributionIds.Of(20);
    private static readonly Guid Teacher = ContributionIds.Of(99);
    private static readonly Guid Reviewer = ContributionIds.Of(1010);

    private InMemoryContributionReader _store = null!;
    private ContributionQueries _queries = null!;

    [SetUp]
    public void SetUp()
    {
        _store = new InMemoryContributionReader();
        _queries = new ContributionQueries(_store);
    }

    // Dodaje doprinos u skladište i vraća ga, jer ID dobija sam doprinos (Guid.NewGuid()).
    private Contribution Add(Guid author, string description = "Opis", int task = 101)
    {
        var contribution = new Contribution(ContributionIds.Of(task), author, ContributionIds.Of(1), description, Array.Empty<Evidence>());
        _store.Add(contribution);
        return contribution;
    }

    [Test]
    public void List_Student_VidiSamoSvoje()
    {
        Add(Student);
        Add(OtherStudent);

        var result = _queries.List(new Viewer(Student, ViewerRole.Student));

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].AuthorId, Is.EqualTo(Student));
    }

    [Test]
    public void List_Nastavnik_VidiSve()
    {
        Add(Student);
        Add(OtherStudent);

        var result = _queries.List(new Viewer(Teacher, ViewerRole.Teacher));

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public void List_StudentBezDoprinosa_VracaPraznuListu()
    {
        Add(OtherStudent);

        var result = _queries.List(new Viewer(Student, ViewerRole.Student));

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void TryGetDetails_SopstveniDoprinos_VracaDetalje()
    {
        var c = Add(Student, "Prvi opis");

        var ok = _queries.TryGetDetails(new Viewer(Student, ViewerRole.Student), c.Id, out var dto, out var error);

        Assert.That(ok, Is.True);
        Assert.That(error, Is.Empty);
        Assert.That(dto!.CurrentRevision.Description, Is.EqualTo("Prvi opis"));
        Assert.That(dto.Status, Is.EqualTo("Podnet"));
    }

    [Test]
    public void TryGetDetails_VracaIdZaduzenja()
    {
        var c = Add(Student, task: 101);

        _queries.TryGetDetails(new Viewer(Student, ViewerRole.Student), c.Id, out var dto, out _);

        Assert.That(dto!.IdTask, Is.EqualTo(ContributionIds.Of(101)));
    }

    [Test]
    public void TryGetDetails_TudjiDoprinos_Odbijeno()
    {
        var c = Add(Student);

        var ok = _queries.TryGetDetails(new Viewer(OtherStudent, ViewerRole.Student), c.Id, out var dto, out var error);

        Assert.That(ok, Is.False);
        Assert.That(dto, Is.Null);
        Assert.That(error, Is.Not.Empty);
    }

    [Test]
    public void TryGetDetails_NepostojeciId_Odbijeno()
    {
        var ok = _queries.TryGetDetails(new Viewer(Student, ViewerRole.Student), ContributionIds.Of(123), out var dto, out _);

        Assert.That(ok, Is.False);
        Assert.That(dto, Is.Null);
    }

    [Test]
    public void TryGetDetails_NepostojeciITudji_ImajuIstuPoruku()
    {
        var c = Add(Student);
        var other = new Viewer(OtherStudent, ViewerRole.Student);

        _queries.TryGetDetails(other, c.Id, out _, out var tudji);
        _queries.TryGetDetails(other, ContributionIds.Of(999), out _, out var nepostojeci);

        Assert.That(tudji, Is.EqualTo(nepostojeci));
    }

    [Test]
    public void TryGetDetails_Nastavnik_MozeDaOtvoriTudjiDoprinos()
    {
        var c = Add(Student);

        var ok = _queries.TryGetDetails(new Viewer(Teacher, ViewerRole.Teacher), c.Id, out var dto, out _);

        Assert.That(ok, Is.True);
        Assert.That(dto, Is.Not.Null);
    }

    [Test]
    public void TryGetDetails_PosleDopune_CuvaRanijuVerziju()
    {
        var c = Add(Student, "Prvi opis");
        c.ReturnForSupplement(Reviewer, "Dopuni opis", out _);
        c.Supplement(Student, "Drugi opis", Array.Empty<Evidence>(), out _);

        _queries.TryGetDetails(new Viewer(Student, ViewerRole.Student), c.Id, out var dto, out _);

        Assert.That(dto!.History, Has.Count.EqualTo(2));
        Assert.That(dto.History[0].Description, Is.EqualTo("Prvi opis"));
        Assert.That(dto.History[0].ReviewerNote, Is.EqualTo("Dopuni opis"));
        Assert.That(dto.CurrentRevision.Description, Is.EqualTo("Drugi opis"));
        Assert.That(dto.Status, Is.EqualTo("Podnet"));
    }

    [Test]
    public void TryGetDetails_VracenNaDopunu_PrikazujeStanje()
    {
        var c = Add(Student);
        c.ReturnForSupplement(Reviewer, "Dopuni", out _);

        _queries.TryGetDetails(new Viewer(Student, ViewerRole.Student), c.Id, out var dto, out _);

        Assert.That(dto!.Status, Is.EqualTo("Vraćen na dopunu"));
    }

    [Test]
    public void TryGetDetails_Dokaz_PrikazujeVezuIliDatoteku()
    {
        var c = new Contribution(ContributionIds.Of(101), Student, ContributionIds.Of(1), "Opis", new[]
        {
            new Evidence { Link = "https://primer.rs" },
            new Evidence { FilePath = "dokazi/a.pdf" }
        });
        _store.Add(c);

        _queries.TryGetDetails(new Viewer(Student, ViewerRole.Student), c.Id, out var dto, out _);

        var evidence = dto!.CurrentRevision.Evidence;
        Assert.That(evidence[0].Kind, Is.EqualTo("Veza"));
        Assert.That(evidence[0].Value, Is.EqualTo("https://primer.rs"));
        Assert.That(evidence[1].Kind, Is.EqualTo("Datoteka"));
        Assert.That(evidence[1].Value, Is.EqualTo("dokazi/a.pdf"));
    }
}
