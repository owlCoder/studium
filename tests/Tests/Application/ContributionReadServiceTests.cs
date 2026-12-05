using Application.Contributions;
using Domain.Models;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-026 (Read): servis pregleda doprinosa testiran sa Moq zavisnostima, bez infrastrukture.
/// Pravo pristupa: autor vidi svoje, nastavno osoblje vidi doprinose izvođenja na kojima je angažovano.
/// </summary>
[TestFixture]
public class ContributionReadServiceTests
{
    private static readonly Guid StudentId = ContributionIds.Of(10);
    private static readonly Guid OtherStudentId = ContributionIds.Of(20);
    private static readonly Guid TeacherId = ContributionIds.Of(99);
    private static readonly Guid OfferingId = ContributionIds.Of(500);
    private static readonly Guid OtherOfferingId = ContributionIds.Of(501);

    private static readonly ContributionViewer Student = ContributionViewer.Student(StudentId);
    private static readonly ContributionViewer Teacher = new(TeacherId, new[] { OfferingId });
    private static readonly ContributionViewer TeacherOfOtherOffering = new(TeacherId, new[] { OtherOfferingId });

    private Mock<IContributionReader> _reader = null!;
    private Mock<IContributionOfferingReader> _offerings = null!;
    private ContributionReadService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _reader = new Mock<IContributionReader>();
        _offerings = new Mock<IContributionOfferingReader>();
        _service = new ContributionReadService(_reader.Object, _offerings.Object);
    }

    // Pravi doprinos, vezuje njegovo zaduženje za izvođenje (ili ga ostavlja bez izvođenja) i uči čitač da ga nađe po ID-u.
    private Contribution Existing(Guid authorId, Guid? offeringId, string description = "Opis")
    {
        var taskId = Guid.NewGuid();
        var contribution = new Contribution(taskId, authorId, ContributionIds.Of(1), description, Array.Empty<Evidence>());
        _reader.Setup(r => r.GetById(contribution.Id)).Returns(contribution);
        _offerings.Setup(o => o.FindOfferingId(taskId)).Returns(offeringId);
        return contribution;
    }

    private void AllContributions(params Contribution[] items)
    {
        IReadOnlyList<Contribution> list = items;
        _reader.Setup(r => r.GetAll()).Returns(list);
    }

    private void ContributionsOf(Guid authorId, params Contribution[] items)
    {
        IReadOnlyList<Contribution> list = items;
        _reader.Setup(r => r.GetByAuthor(authorId)).Returns(list);
    }

    // ---------- List ----------

    [Test]
    public void List_Student_VracaSamoSopstveneDoprinose()
    {
        var own = Existing(StudentId, OfferingId);
        ContributionsOf(StudentId, own);

        var result = _service.List(Student);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Select(c => c.Id), Is.EqualTo(new[] { own.Id }));
        Assert.That(result.Value![0].AuthorId, Is.EqualTo(StudentId));
    }

    [Test]
    public void List_Student_CitaSamoSopstveneDoprinose_NeCitaSve()
    {
        ContributionsOf(StudentId);

        _service.List(Student);

        _reader.Verify(r => r.GetByAuthor(StudentId), Times.Once());
        _reader.Verify(r => r.GetAll(), Times.Never());
    }

    [Test]
    public void List_StudentBezDoprinosa_VracaUspehSaPraznomListom()
    {
        ContributionsOf(StudentId);

        var result = _service.List(Student);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public void List_Nastavnik_VidiDoprinoseSvogIzvodjenja()
    {
        var first = Existing(StudentId, OfferingId);
        var second = Existing(OtherStudentId, OfferingId);
        AllContributions(first, second);

        var result = _service.List(Teacher);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Select(c => c.Id), Is.EquivalentTo(new[] { first.Id, second.Id }));
        _reader.Verify(r => r.GetAll(), Times.Once());
    }

    [Test]
    public void List_Nastavnik_NeVidiDoprinoseDrugogIzvodjenja()
    {
        var mine = Existing(StudentId, OfferingId);
        var foreign = Existing(OtherStudentId, OtherOfferingId);
        AllContributions(mine, foreign);

        var result = _service.List(Teacher);

        Assert.That(result.Value!.Select(c => c.Id), Is.EquivalentTo(new[] { mine.Id }));
    }

    [Test]
    public void List_NastavnikDrugogIzvodjenja_VracaPraznuListu()
    {
        AllContributions(Existing(StudentId, OfferingId));

        var result = _service.List(TeacherOfOtherOffering);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public void List_ZaduzenjeBezPoznatogIzvodjenja_OsobljeNeVidi_AliAutorVidi()
    {
        var own = Existing(StudentId, offeringId: null);
        AllContributions(own);
        ContributionsOf(StudentId, own);

        Assert.That(_service.List(Teacher).Value, Is.Empty);
        Assert.That(_service.List(Student).Value!.Select(c => c.Id), Is.EqualTo(new[] { own.Id }));
    }

    [Test]
    public void List_NastavnikKojiJeAutor_VidiSopstveneIDoprinoseSvogIzvodjenja()
    {
        var own = Existing(TeacherId, OtherOfferingId);
        var ofOffering = Existing(StudentId, OfferingId);
        AllContributions(own, ofOffering);

        var result = _service.List(Teacher);

        Assert.That(result.Value!.Select(c => c.Id), Is.EquivalentTo(new[] { own.Id, ofOffering.Id }));
    }

    [Test]
    public void List_SortiraOdNajnovijeIzmene()
    {
        var older = Existing(StudentId, OfferingId, "Stariji");
        var newer = Existing(StudentId, OfferingId, "Noviji");
        older.ChangedAt = new DateTime(2026, 12, 1, 10, 0, 0);
        newer.ChangedAt = new DateTime(2026, 12, 2, 10, 0, 0);
        ContributionsOf(StudentId, older, newer);

        var result = _service.List(Student);

        Assert.That(result.Value!.Select(c => c.Id), Is.EqualTo(new[] { newer.Id, older.Id }));
    }

    [Test]
    public void List_KorisnikSaPraznimId_VracaGreskuKorisnikObavezanIPraznuListu()
    {
        var result = _service.List(ContributionViewer.Student(Guid.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.UserRequired));
        Assert.That(result.Value, Is.Empty);
        _reader.Verify(r => r.GetAll(), Times.Never());
        _reader.Verify(r => r.GetByAuthor(It.IsAny<Guid>()), Times.Never());
    }

    [Test]
    public void List_BezKorisnika_VracaGreskuKorisnikObavezan()
    {
        var result = _service.List(null!);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.UserRequired));
        Assert.That(result.Value, Is.Empty);
    }

    // ---------- GetDetails ----------

    [Test]
    public void GetDetails_SopstveniDoprinos_VracaDetalje()
    {
        var own = Existing(StudentId, OfferingId, "Prvi opis");

        var result = _service.GetDetails(Student, own.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Id, Is.EqualTo(own.Id));
        Assert.That(result.Value.IdTask, Is.EqualTo(own.IdTask));
        Assert.That(result.Value.CurrentRevision.Description, Is.EqualTo("Prvi opis"));
        Assert.That(result.Value.Status, Is.EqualTo("Podnet"));
    }

    [Test]
    public void GetDetails_NepostojeciId_VracaNijeDostupanSaPraznimDetaljima()
    {
        var result = _service.GetDetails(Student, ContributionIds.Of(123));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.NotAvailable));
        Assert.That(result.Value, Is.Not.Null);
        Assert.That(result.Value!.Id, Is.EqualTo(Guid.Empty));
        _offerings.Verify(o => o.FindOfferingId(It.IsAny<Guid>()), Times.Never());
    }

    [Test]
    public void GetDetails_TudjiDoprinos_VracaNijeDostupan()
    {
        var foreign = Existing(OtherStudentId, OfferingId);

        var result = _service.GetDetails(Student, foreign.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.NotAvailable));
        Assert.That(result.Value!.Id, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void GetDetails_NepostojeciITudji_ImajuIstiKodGreske()
    {
        var foreign = Existing(OtherStudentId, OfferingId);

        var tudji = _service.GetDetails(Student, foreign.Id);
        var nepostojeci = _service.GetDetails(Student, ContributionIds.Of(999));

        Assert.That(tudji.Error, Is.EqualTo(nepostojeci.Error));
    }

    [Test]
    public void GetDetails_Nastavnik_MozeDaOtvoriTudjiDoprinosSvogIzvodjenja()
    {
        var foreign = Existing(StudentId, OfferingId);

        var result = _service.GetDetails(Teacher, foreign.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Id, Is.EqualTo(foreign.Id));
        _offerings.Verify(o => o.FindOfferingId(foreign.IdTask), Times.Once());
    }

    [Test]
    public void GetDetails_NastavnikDrugogIzvodjenja_VracaNijeDostupan()
    {
        var foreign = Existing(StudentId, OfferingId);

        var result = _service.GetDetails(TeacherOfOtherOffering, foreign.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.NotAvailable));
    }

    [Test]
    public void GetDetails_ZaduzenjeBezPoznatogIzvodjenja_OsobljeDobijaNijeDostupan()
    {
        var foreign = Existing(StudentId, offeringId: null);

        var result = _service.GetDetails(Teacher, foreign.Id);

        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.NotAvailable));
    }

    [Test]
    public void GetDetails_KorisnikSaPraznimId_VracaKorisnikObavezan_ANeCitaDoprinos()
    {
        var result = _service.GetDetails(ContributionViewer.Student(Guid.Empty), ContributionIds.Of(1));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.UserRequired));
        _reader.Verify(r => r.GetById(It.IsAny<Guid>()), Times.Never());
    }

    [Test]
    public void GetDetails_BezKorisnika_VracaKorisnikObavezan()
    {
        var result = _service.GetDetails(null!, ContributionIds.Of(1));

        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.UserRequired));
    }

    [Test]
    public void GetDetails_PosleDopune_CuvaRanijuVerziju()
    {
        var own = Existing(StudentId, OfferingId, "Prvi opis");
        own.ReturnForSupplement(TeacherId, "Dopuni opis", out _);
        own.Supplement(StudentId, "Drugi opis", Array.Empty<Evidence>(), out _);

        var dto = _service.GetDetails(Student, own.Id).Value!;

        Assert.That(dto.History, Has.Count.EqualTo(2));
        Assert.That(dto.History[0].Description, Is.EqualTo("Prvi opis"));
        Assert.That(dto.History[0].ReviewerNote, Is.EqualTo("Dopuni opis"));
        Assert.That(dto.CurrentRevision.Description, Is.EqualTo("Drugi opis"));
        Assert.That(dto.Status, Is.EqualTo("Podnet"));
    }

    [Test]
    public void GetDetails_VracenNaDopunu_PrikazujeStanje()
    {
        var own = Existing(StudentId, OfferingId);
        own.ReturnForSupplement(TeacherId, "Dopuni", out _);

        var dto = _service.GetDetails(Student, own.Id).Value!;

        Assert.That(dto.Status, Is.EqualTo("Vraćen na dopunu"));
    }

    [Test]
    public void GetDetails_Potvrdjen_PrikazujeStanjeINapomenu()
    {
        var own = Existing(StudentId, OfferingId);
        own.Confirm(TeacherId, "Odobreno", out _);

        var dto = _service.GetDetails(Student, own.Id).Value!;

        Assert.That(dto.Status, Is.EqualTo("Potvrđen"));
        Assert.That(dto.CurrentRevision.ReviewerNote, Is.EqualTo("Odobreno"));
    }

    [Test]
    public void GetDetails_Dokaz_PrikazujeVezuIliDatoteku()
    {
        var taskId = Guid.NewGuid();
        var withEvidence = new Contribution(taskId, StudentId, ContributionIds.Of(1), "Opis", new[]
        {
            new Evidence { Link = "https://primer.rs" },
            new Evidence { FilePath = "dokazi/a.pdf" }
        });
        _reader.Setup(r => r.GetById(withEvidence.Id)).Returns(withEvidence);

        var evidence = _service.GetDetails(Student, withEvidence.Id).Value!.CurrentRevision.Evidence;

        Assert.That(evidence[0].Kind, Is.EqualTo("Veza"));
        Assert.That(evidence[0].Value, Is.EqualTo("https://primer.rs"));
        Assert.That(evidence[1].Kind, Is.EqualTo("Datoteka"));
        Assert.That(evidence[1].Value, Is.EqualTo("dokazi/a.pdf"));
    }
}
