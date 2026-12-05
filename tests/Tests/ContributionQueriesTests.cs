using Application.Contributions;
using Domain.Models;
using Infrastructure.Contributions;
using NUnit.Framework;

namespace Tests;

[TestFixture]
public class ContributionQueriesTests
{
    private static readonly Guid StudentId = ContributionIds.Of(10);
    private static readonly Guid OtherStudentId = ContributionIds.Of(20);
    private static readonly Guid TeacherId = ContributionIds.Of(99);
    private static readonly Guid OfferingId = ContributionIds.Of(500);
    private static readonly Guid OtherOfferingId = ContributionIds.Of(501);

    private InMemoryContributionReader _store = null!;
    private InMemoryContributionOfferingReader _offerings = null!;
    private ContributionQueries _queries = null!;

    private static readonly ContributionViewer Student = ContributionViewer.Student(StudentId);
    private static readonly ContributionViewer Teacher = new(TeacherId, new[] { OfferingId });
    private static readonly ContributionViewer TeacherOfOtherOffering = new(TeacherId, new[] { OtherOfferingId });

    [SetUp]
    public void SetUp()
    {
        _store = new InMemoryContributionReader();
        _offerings = new InMemoryContributionOfferingReader();
        _queries = new ContributionQueries(_store, _offerings);
    }

    // Svaki doprinos dobija novo zaduženje, vezano za zadato izvođenje (ili za podrazumevano OfferingId).
    private Contribution Add(Guid author, string description = "Opis", Guid? offeringId = null, bool linkTask = true)
    {
        var taskId = Guid.NewGuid();
        if (linkTask)
            _offerings.Link(taskId, offeringId ?? OfferingId);

        var contribution = new Contribution(taskId, author, ContributionIds.Of(1), description, Array.Empty<Evidence>());
        _store.Add(contribution);
        return contribution;
    }

    // ---------- Lista ----------

    [Test]
    public void List_Student_VidiSamoSvoje()
    {
        var own = Add(StudentId);
        Add(OtherStudentId);

        var result = _queries.List(Student);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Id, Is.EqualTo(own.Id));
        Assert.That(result[0].AuthorId, Is.EqualTo(StudentId));
    }

    [Test]
    public void List_StudentBezDoprinosa_VracaPraznuListu()
    {
        Add(OtherStudentId);

        var result = _queries.List(Student);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void List_Nastavnik_VidiDoprinoseSvogIzvodjenja()
    {
        var first = Add(StudentId);
        var second = Add(OtherStudentId);

        var result = _queries.List(Teacher);

        Assert.That(result.Select(c => c.Id), Is.EquivalentTo(new[] { first.Id, second.Id }));
    }

    [Test]
    public void List_Nastavnik_NeVidiDoprinoseDrugogIzvodjenja()
    {
        var mine = Add(StudentId, offeringId: OfferingId);
        Add(OtherStudentId, offeringId: OtherOfferingId);

        var result = _queries.List(Teacher);

        Assert.That(result.Select(c => c.Id), Is.EquivalentTo(new[] { mine.Id }));
    }

    [Test]
    public void List_NastavnikDrugogIzvodjenja_VracaPraznuListu()
    {
        Add(StudentId);

        var result = _queries.List(TeacherOfOtherOffering);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void List_ZaduzenjeBezPoznatogIzvodjenja_OsobljeNeVidi_AliAutorVidi()
    {
        var own = Add(StudentId, linkTask: false);

        Assert.That(_queries.List(Teacher), Is.Empty);
        Assert.That(_queries.List(Student).Select(c => c.Id), Is.EquivalentTo(new[] { own.Id }));
    }

    [Test]
    public void List_NastavnikKojiJeAutor_VidiSvojeIDoprinoseSvogIzvodjenja()
    {
        var own = Add(TeacherId, offeringId: OtherOfferingId);
        var ofOffering = Add(StudentId, offeringId: OfferingId);

        var result = _queries.List(Teacher);

        Assert.That(result.Select(c => c.Id), Is.EquivalentTo(new[] { own.Id, ofOffering.Id }));
    }

    [Test]
    public void List_KorisnikSaPraznimId_NeVidiNista()
    {
        Add(Guid.Empty);

        var result = _queries.List(ContributionViewer.Student(Guid.Empty));

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void List_SortiraOdNajnovijeIzmene()
    {
        var older = Add(StudentId, "Stariji");
        var newer = Add(StudentId, "Noviji");
        older.ChangedAt = new DateTime(2026, 12, 1, 10, 0, 0);
        newer.ChangedAt = new DateTime(2026, 12, 2, 10, 0, 0);

        var result = _queries.List(Student);

        Assert.That(result.Select(c => c.Id), Is.EqualTo(new[] { newer.Id, older.Id }));
    }

    // ---------- Detalji ----------

    [Test]
    public void TryGetDetails_SopstveniDoprinos_VracaDetalje()
    {
        var c = Add(StudentId, "Prvi opis");

        var ok = _queries.TryGetDetails(Student, c.Id, out var dto, out var error);

        Assert.That(ok, Is.True);
        Assert.That(error, Is.Empty);
        Assert.That(dto!.CurrentRevision.Description, Is.EqualTo("Prvi opis"));
        Assert.That(dto.Status, Is.EqualTo("Podnet"));
    }

    [Test]
    public void TryGetDetails_VracaIdZaduzenja()
    {
        var c = Add(StudentId);

        _queries.TryGetDetails(Student, c.Id, out var dto, out _);

        Assert.That(dto!.IdTask, Is.EqualTo(c.IdTask));
    }

    [Test]
    public void TryGetDetails_TudjiDoprinos_Odbijeno()
    {
        var c = Add(StudentId);

        var ok = _queries.TryGetDetails(ContributionViewer.Student(OtherStudentId), c.Id, out var dto, out var error);

        Assert.That(ok, Is.False);
        Assert.That(dto, Is.Null);
        Assert.That(error, Is.Not.Empty);
    }

    [Test]
    public void TryGetDetails_NepostojeciId_Odbijeno()
    {
        var ok = _queries.TryGetDetails(Student, ContributionIds.Of(123), out var dto, out _);

        Assert.That(ok, Is.False);
        Assert.That(dto, Is.Null);
    }

    [Test]
    public void TryGetDetails_NepostojeciITudji_ImajuIstuPoruku()
    {
        var c = Add(StudentId);
        var other = ContributionViewer.Student(OtherStudentId);

        _queries.TryGetDetails(other, c.Id, out _, out var tudji);
        _queries.TryGetDetails(other, ContributionIds.Of(999), out _, out var nepostojeci);

        Assert.That(tudji, Is.EqualTo(nepostojeci));
    }

    [Test]
    public void TryGetDetails_Nastavnik_MozeDaOtvoriTudjiDoprinosSvogIzvodjenja()
    {
        var c = Add(StudentId);

        var ok = _queries.TryGetDetails(Teacher, c.Id, out var dto, out _);

        Assert.That(ok, Is.True);
        Assert.That(dto, Is.Not.Null);
    }

    [Test]
    public void TryGetDetails_NastavnikDrugogIzvodjenja_Odbijeno()
    {
        var c = Add(StudentId, offeringId: OfferingId);

        var ok = _queries.TryGetDetails(TeacherOfOtherOffering, c.Id, out var dto, out var error);

        Assert.That(ok, Is.False);
        Assert.That(dto, Is.Null);
        Assert.That(error, Is.Not.Empty);
    }

    [Test]
    public void TryGetDetails_ZaduzenjeBezPoznatogIzvodjenja_OsobljeOdbijeno()
    {
        var c = Add(StudentId, linkTask: false);

        var ok = _queries.TryGetDetails(Teacher, c.Id, out _, out _);

        Assert.That(ok, Is.False);
    }

    [Test]
    public void TryGetDetails_ZabranjenIPostojeci_ImajuIstuPorukuKaoNepostojeci()
    {
        var c = Add(StudentId, offeringId: OfferingId);

        _queries.TryGetDetails(TeacherOfOtherOffering, c.Id, out _, out var zabranjen);
        _queries.TryGetDetails(TeacherOfOtherOffering, ContributionIds.Of(999), out _, out var nepostojeci);

        Assert.That(zabranjen, Is.EqualTo(nepostojeci));
    }

    [Test]
    public void TryGetDetails_KorisnikSaPraznimId_Odbijeno()
    {
        var c = Add(Guid.Empty);

        var ok = _queries.TryGetDetails(ContributionViewer.Student(Guid.Empty), c.Id, out _, out _);

        Assert.That(ok, Is.False);
    }

    [Test]
    public void TryGetDetails_PosleDopune_CuvaRanijuVerziju()
    {
        var c = Add(StudentId, "Prvi opis");
        c.ReturnForSupplement(TeacherId, "Dopuni opis", out _);
        c.Supplement(StudentId, "Drugi opis", Array.Empty<Evidence>(), out _);

        _queries.TryGetDetails(Student, c.Id, out var dto, out _);

        Assert.That(dto!.History, Has.Count.EqualTo(2));
        Assert.That(dto.History[0].Description, Is.EqualTo("Prvi opis"));
        Assert.That(dto.History[0].ReviewerNote, Is.EqualTo("Dopuni opis"));
        Assert.That(dto.CurrentRevision.Description, Is.EqualTo("Drugi opis"));
        Assert.That(dto.Status, Is.EqualTo("Podnet"));
    }

    [Test]
    public void TryGetDetails_VracenNaDopunu_PrikazujeStanje()
    {
        var c = Add(StudentId);
        c.ReturnForSupplement(TeacherId, "Dopuni", out _);

        _queries.TryGetDetails(Student, c.Id, out var dto, out _);

        Assert.That(dto!.Status, Is.EqualTo("Vraćen na dopunu"));
    }

    [Test]
    public void TryGetDetails_Potvrdjen_PrikazujeStanjeINapomenu()
    {
        var c = Add(StudentId);
        c.Confirm(TeacherId, "Odobreno", out _);

        _queries.TryGetDetails(Student, c.Id, out var dto, out _);

        Assert.That(dto!.Status, Is.EqualTo("Potvrđen"));
        Assert.That(dto.CurrentRevision.ReviewerNote, Is.EqualTo("Odobreno"));
    }

    [Test]
    public void TryGetDetails_Dokaz_PrikazujeVezuIliDatoteku()
    {
        var taskId = Guid.NewGuid();
        var c = new Contribution(taskId, StudentId, ContributionIds.Of(1), "Opis", new[]
        {
            new Evidence { Link = "https://primer.rs" },
            new Evidence { FilePath = "dokazi/a.pdf" }
        });
        _store.Add(c);

        _queries.TryGetDetails(Student, c.Id, out var dto, out _);

        var evidence = dto!.CurrentRevision.Evidence;
        Assert.That(evidence[0].Kind, Is.EqualTo("Veza"));
        Assert.That(evidence[0].Value, Is.EqualTo("https://primer.rs"));
        Assert.That(evidence[1].Kind, Is.EqualTo("Datoteka"));
        Assert.That(evidence[1].Value, Is.EqualTo("dokazi/a.pdf"));
    }

    // ---------- ContributionViewer ----------

    [Test]
    public void Viewer_Student_NijeNastavnoOsoblje()
    {
        Assert.That(Student.IsTeachingStaff, Is.False);
        Assert.That(Student.Teaches(OfferingId), Is.False);
    }

    [Test]
    public void Viewer_Teaches_SamoIzvodjenjaNaKojimaJeAngazovan()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Teacher.IsTeachingStaff, Is.True);
            Assert.That(Teacher.Teaches(OfferingId), Is.True);
            Assert.That(Teacher.Teaches(OtherOfferingId), Is.False);
            Assert.That(Teacher.Teaches(null), Is.False);
        });
    }
}
