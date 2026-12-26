using Domain.Announcements;
using NUnit.Framework;

namespace Tests.Domain.Announcements;

//US-8.1: polja obaveštenja i pravila tabele (stanja i vremena)
[TestFixture]
public sealed class AnnouncementTests
{
    private static readonly Guid Offering = Guid.NewGuid();
    private static readonly Guid Author = Guid.NewGuid();
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static Announcement With(AnnouncementState state, DateTimeOffset publishedAt, DateTimeOffset updatedAt) =>
        Announcement.Restore(Guid.NewGuid(), Offering, Author, "Vežbe u petak", "Tekst.", state, Created, publishedAt, updatedAt);

    [Test]
    public void CreateDraft_PostavljaStanjeNacrtIVremena()
    {
        // Arrange + Act
        var draft = Announcement.CreateDraft(Guid.NewGuid(), Offering, Author, "Vežbe u petak", "Tekst.", Created);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(draft.State, Is.EqualTo(AnnouncementState.Draft));
            Assert.That(draft.CreatedAt, Is.EqualTo(Created));
            Assert.That(draft.UpdatedAt, Is.EqualTo(Created));
            Assert.That(draft.IsPublishedAtSet, Is.False);
            Assert.That(draft.Validate().IsSuccess, Is.True);
        });
    }

    [Test]
    public void PrazanObjekat_ZnaciDaObavestenjeNePostoji()
    {
        var empty = new Announcement();

        Assert.Multiple(() =>
        {
            Assert.That(empty.Id, Is.EqualTo(Guid.Empty));
            Assert.That(empty.Title, Is.Empty);
            Assert.That(empty.Validate().Error, Is.EqualTo(AnnouncementErrorCodes.AnnouncementRequired));
        });
    }

    [Test]
    public void Validate_SvaTriDozvoljenaStanja_Prolaze()
    {
        Assert.Multiple(() =>
        {
            Assert.That(With(AnnouncementState.Draft, default, Created).Validate().IsSuccess, Is.True);
            Assert.That(With(AnnouncementState.Published, Created.AddHours(1), Created.AddHours(1)).Validate().IsSuccess, Is.True);
            Assert.That(With(AnnouncementState.Withdrawn, Created.AddHours(1), Created.AddDays(1)).Validate().IsSuccess, Is.True);
        });
    }

    [TestCase(0)]
    [TestCase(4)]
    [TestCase(99)]
    public void Validate_StanjeVanNacrtObjavljenoPovuceno_VracaStateInvalid(int state)
    {
        // Negativan scenario: ograničenje stanja na Nacrt, Objavljeno i Povučeno.
        var announcement = With((AnnouncementState)state, default, Created);

        Assert.That(announcement.Validate().Error, Is.EqualTo(AnnouncementErrorCodes.StateInvalid));
    }

    [Test]
    public void Validate_NedostajePolje_VracaKodTogPolja()
    {
        // Negativni scenariji: svako obavezno polje ima svoj kod.
        Assert.Multiple(() =>
        {
            Assert.That(Announcement.CreateDraft(Guid.Empty, Offering, Author, "N", "T", Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.AnnouncementRequired));
            Assert.That(Announcement.CreateDraft(Guid.NewGuid(), Guid.Empty, Author, "N", "T", Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.OfferingRequired));
            Assert.That(Announcement.CreateDraft(Guid.NewGuid(), Offering, Guid.Empty, "N", "T", Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.AuthorRequired));
            Assert.That(Announcement.CreateDraft(Guid.NewGuid(), Offering, Author, "   ", "T", Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.TitleRequired));
            Assert.That(Announcement.CreateDraft(Guid.NewGuid(), Offering, Author, "N", "", Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.BodyRequired));
        });
    }

    [Test]
    public void Validate_VremeObjave_MoraOdgovaratiStanju()
    {
        // Negativni scenariji: nacrt nema vreme objave, objavljeno i povučeno ga moraju imati.
        Assert.Multiple(() =>
        {
            Assert.That(With(AnnouncementState.Draft, Created, Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.PublishedAtInvalid));
            Assert.That(With(AnnouncementState.Published, default, Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.PublishedAtInvalid));
            Assert.That(With(AnnouncementState.Withdrawn, default, Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.PublishedAtInvalid));
        });
    }

    [Test]
    public void Validate_VremePreNastanka_VracaTimesInvalid()
    {
        // Negativni scenariji: izmena i objava ne mogu biti pre nastanka.
        Assert.Multiple(() =>
        {
            Assert.That(With(AnnouncementState.Draft, default, Created.AddMinutes(-1)).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.TimesInvalid));
            Assert.That(With(AnnouncementState.Published, Created.AddMinutes(-1), Created).Validate().Error, Is.EqualTo(AnnouncementErrorCodes.TimesInvalid));
        });
    }
}
