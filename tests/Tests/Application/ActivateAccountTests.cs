using Application.Auth;
using Application.Sessions;
using Application.Time;
using Domain.Users;
using Infrastructure.Security;
using Infrastructure.Sessions;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-002 Aktivacija naloga: jednokratan, vremenski ograničen token za postavljanje prve lozinke.
/// Koriste se prave komponente (heširanje, tokeni, memorijsko skladište); lažiran je samo sat,
/// da bi se istek tokena mogao proveriti bez čekanja.
/// </summary>
[TestFixture]
public sealed class ActivateAccountTests
{
    private const string Username = "marko.markovic";
    private const string NewPassword = "Nova-Lozinka-1";

    private static readonly DateTimeOffset Start = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(24);

    private FakeClock _clock = null!;
    private SecureSessionTokenProvider _tokens = null!;
    private Pbkdf2PasswordHasher _hasher = null!;
    private User _user = null!;
    private InMemoryUserStore _store = null!;
    private ActivateAccountHandler _handler = null!;
    private string _token = null!;

    [SetUp]
    public void SetUp()
    {
        _clock = new FakeClock(Start);
        _tokens = new SecureSessionTokenProvider();
        // Manje iteracija nego u produkciji, samo da testovi budu brzi.
        _hasher = new Pbkdf2PasswordHasher(iterations: 1000);

        // Nalog je kreiran bez početne lozinke (ST-001) i dobio je aktivacioni token.
        _user = new User(Guid.NewGuid(), Username, UserRole.Student,
            passwordHash: null, isActive: true);
        _token = IssueToken(_user);

        _store = new InMemoryUserStore(new[] { _user });
        _handler = new ActivateAccountHandler(_store, _hasher, _tokens, _clock);
    }

    // ---------- Pomoćne metode ----------

    private string IssueToken(User user)
    {
        string token = _tokens.Generate();
        user.IssueActivationToken(_tokens.Hash(token), _clock.UtcNow + TokenLifetime, _clock.UtcNow);
        return token;
    }

    private Task<ActivateAccountResult> Activate(
        string token, string password = NewPassword, string username = Username)
    {
        return _handler.HandleAsync(new ActivateAccountCommand
        {
            Username = username,
            Token = token,
            Password = password
        });
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateTimeOffset start) => UtcNow = start;

        public DateTimeOffset UtcNow { get; private set; }

        public void Advance(TimeSpan by) => UtcNow += by;
    }

    // ---------- Uspeh: postavljanje prve lozinke i poništavanje tokena ----------

    [Test]
    public async Task Uspeh_PostavljaLozinku_I_PonistavaToken()
    {
        var result = await Activate(_token);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ActivateAccountResult.Success));
            Assert.That(_user.IsActivated, Is.True);
            Assert.That(_hasher.Verify(NewPassword, _user.PasswordHash!), Is.True);
            Assert.That(_user.ActivationTokenHash, Is.Null);
            Assert.That(_user.ActivationTokenExpiresAt, Is.Null);
            Assert.That(_user.IsActive, Is.True);
        });
    }

    [Test]
    public void Token_SeCuvaSamoKaoHes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_user.ActivationTokenHash, Is.Not.EqualTo(_token));
            Assert.That(_user.ActivationTokenHash, Is.EqualTo(_tokens.Hash(_token)));
        });
    }

    // ---------- Jednokratnost ----------

    [Test]
    public async Task PonovnaUpotrebaIstogTokena_SeOdbija_I_NeMenjaLozinku()
    {
        await Activate(_token);
        string? hashPoslePrveAktivacije = _user.PasswordHash;

        var second = await Activate(_token, password: "Druga-Lozinka-2");

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.EqualTo(ActivateAccountResult.InvalidToken));
            Assert.That(_user.PasswordHash, Is.EqualTo(hashPoslePrveAktivacije));
            Assert.That(_hasher.Verify(NewPassword, _user.PasswordHash!), Is.True);
        });
    }

    [Test]
    public async Task NoviToken_PonistavaStari()
    {
        string stari = _token;
        string novi = IssueToken(_user);

        var saStarim = await Activate(stari);
        var saNovim = await Activate(novi);

        Assert.Multiple(() =>
        {
            Assert.That(saStarim, Is.EqualTo(ActivateAccountResult.InvalidToken));
            Assert.That(saNovim, Is.EqualTo(ActivateAccountResult.Success));
        });
    }

    [Test]
    public async Task AktiviranNalog_NeMozeDobitiNoviToken()
    {
        await Activate(_token);

        Assert.Throws<InvalidOperationException>(() => IssueToken(_user));
    }

    // ---------- Vremensko ograničenje ----------

    [TestCase(0)]   // tačno u trenutku isteka
    [TestCase(1)]   // sekund posle
    [TestCase(3600)] // sat posle
    public async Task IstekaoToken_SeOdbija(int sekundiPosleIsteka)
    {
        _clock.Advance(TokenLifetime + TimeSpan.FromSeconds(sekundiPosleIsteka));

        var result = await Activate(_token);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ActivateAccountResult.InvalidToken));
            Assert.That(_user.IsActivated, Is.False);
        });
    }

    [Test]
    public async Task TokenNeposrednoPredIstek_JosVazi()
    {
        _clock.Advance(TokenLifetime - TimeSpan.FromSeconds(1));

        var result = await Activate(_token);

        Assert.That(result, Is.EqualTo(ActivateAccountResult.Success));
    }

    // ---------- Odbijanja ----------

    [Test]
    public async Task PogresanToken_SeOdbija_A_PraviTokenIdaljeVazi()
    {
        var pogresan = await Activate(_tokens.Generate());
        var pravi = await Activate(_token);

        Assert.Multiple(() =>
        {
            Assert.That(pogresan, Is.EqualTo(ActivateAccountResult.InvalidToken));
            Assert.That(pravi, Is.EqualTo(ActivateAccountResult.Success));
        });
    }

    [Test]
    public async Task NepoznatKorisnik_DobijaIstiOdgovorKaoPogresanToken()
    {
        var result = await Activate(_token, username: "ne.postoji");

        Assert.That(result, Is.EqualTo(ActivateAccountResult.InvalidToken));
    }

    [Test]
    public async Task DeaktiviranNalog_NeMozeDaSeAktivira()
    {
        var deaktiviran = new User(Guid.NewGuid(), "stari.nalog", UserRole.Teacher,
            passwordHash: null, isActive: false);
        string token = IssueToken(deaktiviran);
        var handler = new ActivateAccountHandler(
            new InMemoryUserStore(new[] { deaktiviran }), _hasher, _tokens, _clock);

        var result = await handler.HandleAsync(new ActivateAccountCommand
        {
            Username = "stari.nalog",
            Token = token,
            Password = NewPassword
        });

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(ActivateAccountResult.InvalidToken));
            Assert.That(deaktiviran.IsActivated, Is.False);
            Assert.That(deaktiviran.IsActive, Is.False);
        });
    }

    [TestCase("", "neki-token", NewPassword)]
    [TestCase("   ", "neki-token", NewPassword)]
    [TestCase(Username, "", NewPassword)]
    [TestCase(Username, "neki-token", "")]
    public async Task PrazanUnos_SeOdbija(string username, string token, string password)
    {
        var result = await Activate(token, password, username);

        Assert.That(result, Is.EqualTo(ActivateAccountResult.InvalidInput));
    }

    [Test]
    public async Task KratkaLozinka_SeOdbija_A_TokenSeNeTrosi()
    {
        var kratka = await Activate(_token, password: "kratka");
        var ispravna = await Activate(_token);

        Assert.Multiple(() =>
        {
            Assert.That(kratka, Is.EqualTo(ActivateAccountResult.InvalidPassword));
            Assert.That(ispravna, Is.EqualTo(ActivateAccountResult.Success));
        });
    }

    // ---------- Primer iz specifikacije ----------

    /// <summary>
    /// "Nalog je kreiran bez početne lozinke. Korisnik preuzima jednokratni aktivacioni token,
    /// postavlja lozinku i zatim može da se prijavi. Ponovna upotreba istog tokena se odbija."
    /// </summary>
    [Test]
    public async Task PrimerIzSpecifikacije_AktivacijaPaPrijava_PonovnaUpotrebaSeOdbija()
    {
        var login = new LoginHandler(_store, _hasher,
            new SessionIssuer(new InMemorySessionStore(), _tokens, _clock,
                new SessionSettings(TimeSpan.FromHours(8))));

        // 1. Pre aktivacije prijava nije moguća (nalog nema lozinku).
        var prijavaPre = await login.HandleAsync(new LoginCommand(Username, NewPassword));

        // 2. Korisnik tokenom postavlja lozinku.
        var aktivacija = await Activate(_token);

        // 3. Sada može da se prijavi.
        var prijavaPosle = await login.HandleAsync(new LoginCommand(Username, NewPassword));

        // 4. Ponovna upotreba istog tokena se odbija.
        var ponovo = await Activate(_token, password: "Napadac-Lozinka-9");

        // 5. Stara lozinka i dalje važi, napadačeva ne.
        var prijavaNapadaca = await login.HandleAsync(new LoginCommand(Username, "Napadac-Lozinka-9"));

        Assert.Multiple(() =>
        {
            Assert.That(prijavaPre.Succeeded, Is.False);
            Assert.That(aktivacija, Is.EqualTo(ActivateAccountResult.Success));
            Assert.That(prijavaPosle.Succeeded, Is.True);
            Assert.That(prijavaPosle.Identity!.UserId, Is.EqualTo(_user.Id));
            Assert.That(ponovo, Is.EqualTo(ActivateAccountResult.InvalidToken));
            Assert.That(prijavaNapadaca.Succeeded, Is.False);
        });
    }
}