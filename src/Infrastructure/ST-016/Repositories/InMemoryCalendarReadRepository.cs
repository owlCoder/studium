using Studium.Domain.ST015.Repositories;
using Studium.Domain.ST016.Enums;
using Studium.Domain.ST016.Repositories;
using Studium.Domain.ST016.ValueObjects;

namespace Studium.Infrastructure.ST016.Repositories;

public sealed record ZadatakNaIzvodjenju(
    Guid ZadatakId,
    Guid IzvodjenjeId,
    string Naziv,
    bool Objavljeno = true
);

public sealed record AktivnostIzvodjenja(
    Guid Id,
    Guid IzvodjenjeId,
    string Naziv,
    DateTime Vreme,
    VrstaAktivnosti Vrsta,
    string UrlVeze,
    bool Objavljeno = true
);

public sealed class InMemoryCalendarReadRepository(IRokoviRepository rokoviRepository) : ICalendarReadRepository
{
    private readonly Dictionary<Guid, HashSet<Guid>> _studentiPoIzvodjenju = new();
    private readonly Dictionary<Guid, HashSet<Guid>> _nastavniciPoIzvodjenju = new();
    private readonly List<ZadatakNaIzvodjenju> _zadaci = new();
    private readonly List<AktivnostIzvodjenja> _ostaleAktivnosti = new();

    public void DodajStudentaNaIzvodjenje(Guid izvodjenjeId, Guid studentId)
    {
        if (!_studentiPoIzvodjenju.TryGetValue(izvodjenjeId, out var skup))
        {
            skup = new HashSet<Guid>();
            _studentiPoIzvodjenju[izvodjenjeId] = skup;
        }
        skup.Add(studentId);
    }

    public void DodajNastavnikaNaIzvodjenje(Guid izvodjenjeId, Guid nastavnikId)
    {
        if (!_nastavniciPoIzvodjenju.TryGetValue(izvodjenjeId, out var skup))
        {
            skup = new HashSet<Guid>();
            _nastavniciPoIzvodjenju[izvodjenjeId] = skup;
        }
        skup.Add(nastavnikId);
    }

    public void DodajZadatakNaIzvodjenje(ZadatakNaIzvodjenju zadatak) => _zadaci.Add(zadatak);

    public void DodajAktivnostNaIzvodjenje(AktivnostIzvodjenja aktivnost) => _ostaleAktivnosti.Add(aktivnost);

    public async Task<IEnumerable<CalendarEvent>> GetMonthlyEventsAsync(
        Guid izvodjenjeId,
        Guid korisnikId,
        int godina,
        int mesec,
        CancellationToken ct)
    {
        if (godina is < 2000 or > 2100)
            throw new ArgumentOutOfRangeException(nameof(godina), "Godina nije u validnom opsegu.");

        if (mesec is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(mesec), "Mesec mora biti između 1 i 12.");

        ProveriPristupIzvodjenju(izvodjenjeId, korisnikId);

        var sviDogadjaji = await PribaviSveDogadjajeZaKorisnikaAsync(izvodjenjeId, korisnikId, ct);

        return sviDogadjaji
            .Where(e => e.Vreme.Year == godina && e.Vreme.Month == mesec)
            .OrderBy(e => e.Vreme)
            .ToList();
    }

    public async Task<IEnumerable<CalendarEvent>> GetDailyEventsAsync(
        Guid izvodjenjeId,
        Guid korisnikId,
        DateOnly datum,
        CancellationToken ct)
    {
        ProveriPristupIzvodjenju(izvodjenjeId, korisnikId);

        var sviDogadjaji = await PribaviSveDogadjajeZaKorisnikaAsync(izvodjenjeId, korisnikId, ct);

        return sviDogadjaji
            .Where(e => DateOnly.FromDateTime(e.Vreme) == datum)
            .OrderBy(e => e.Vreme)
            .ToList();
    }

    public Task<bool> MozePristupitiIzvoruAsync(
        Guid izvodjenjeId,
        Guid korisnikId,
        Guid izvorId,
        CancellationToken ct)
    {
        if (!JeClanIzvodjenja(izvodjenjeId, korisnikId))
            return Task.FromResult(false);

        var jeNastavnik = JeNastavnikNaIzvodjenju(izvodjenjeId, korisnikId);

        var zadatak = _zadaci.FirstOrDefault(z => z.ZadatakId == izvorId && z.IzvodjenjeId == izvodjenjeId);
        if (zadatak is not null)
            return Task.FromResult(jeNastavnik || zadatak.Objavljeno);

        var aktivnost = _ostaleAktivnosti.FirstOrDefault(a => a.Id == izvorId && a.IzvodjenjeId == izvodjenjeId);
        if (aktivnost is not null)
            return Task.FromResult(jeNastavnik || aktivnost.Objavljeno);

        return Task.FromResult(false);
    }

    private bool JeStudentNaIzvodjenju(Guid izvodjenjeId, Guid korisnikId) =>
        _studentiPoIzvodjenju.TryGetValue(izvodjenjeId, out var studenti) && studenti.Contains(korisnikId);

    private bool JeNastavnikNaIzvodjenju(Guid izvodjenjeId, Guid korisnikId) =>
        _nastavniciPoIzvodjenju.TryGetValue(izvodjenjeId, out var nastavnici) && nastavnici.Contains(korisnikId);

    private bool JeClanIzvodjenja(Guid izvodjenjeId, Guid korisnikId) =>
        JeStudentNaIzvodjenju(izvodjenjeId, korisnikId) || JeNastavnikNaIzvodjenju(izvodjenjeId, korisnikId);

    private void ProveriPristupIzvodjenju(Guid izvodjenjeId, Guid korisnikId)
    {
        if (!JeClanIzvodjenja(izvodjenjeId, korisnikId))
            throw new UnauthorizedAccessException("Korisnik nije član zadatog izvođenja predmeta.");
    }

    private async Task<List<CalendarEvent>> PribaviSveDogadjajeZaKorisnikaAsync(
        Guid izvodjenjeId,
        Guid korisnikId,
        CancellationToken ct)
    {
        var rezultat = new List<CalendarEvent>();
        var jeNastavnik = JeNastavnikNaIzvodjenju(izvodjenjeId, korisnikId);

        foreach (var meta in _zadaci.Where(z => z.IzvodjenjeId == izvodjenjeId))
        {
            if (!jeNastavnik && !meta.Objavljeno)
                continue;

            var zadatak = await rokoviRepository.GetZadatakAsync(meta.ZadatakId, ct);
            if (zadatak is null)
                continue;

            if (jeNastavnik)
            {
                var produzenja = new List<string>();
                if (_studentiPoIzvodjenju.TryGetValue(izvodjenjeId, out var studenti))
                {
                    foreach (var studentId in studenti)
                    {
                        var studentRok = await rokoviRepository.GetStudentRokAsync(studentId, zadatak.Id, ct);
                        if (studentRok?.PojedinacniRok is not null)
                        {
                            produzenja.Add($"Student {studentId}: {studentRok.PojedinacniRok:dd.MM.yyyy HH:mm}");
                        }
                    }
                }

                var napomena = produzenja.Count > 0
                    ? $"Posebna produženja: {string.Join("; ", produzenja)}"
                    : "Nema posebnih produženja";

                rezultat.Add(new CalendarEvent(
                    IzvorId: zadatak.Id,
                    IzvodjenjeId: izvodjenjeId,
                    Naziv: meta.Naziv,
                    Vreme: zadatak.ZajednickiRok,
                    Vrsta: VrstaAktivnosti.Zadatak,
                    UrlVeze: $"/offerings/{izvodjenjeId}/assignments/{zadatak.Id}",
                    NapomenaProduzenja: napomena
                ));
            }
            else
            {
                var studentRok = await rokoviRepository.GetStudentRokAsync(korisnikId, zadatak.Id, ct);
                var primenljiviRok = studentRok is not null
                    ? studentRok.IzracunajPrimenljiviRok(zadatak.ZajednickiRok)
                    : zadatak.ZajednickiRok;

                rezultat.Add(new CalendarEvent(
                    IzvorId: zadatak.Id,
                    IzvodjenjeId: izvodjenjeId,
                    Naziv: meta.Naziv,
                    Vreme: primenljiviRok,
                    Vrsta: VrstaAktivnosti.Zadatak,
                    UrlVeze: $"/offerings/{izvodjenjeId}/assignments/{zadatak.Id}"
                ));
            }
        }

        foreach (var akt in _ostaleAktivnosti.Where(a => a.IzvodjenjeId == izvodjenjeId))
        {
            if (!jeNastavnik && !akt.Objavljeno)
                continue;

            rezultat.Add(new CalendarEvent(
                IzvorId: akt.Id,
                IzvodjenjeId: izvodjenjeId,
                Naziv: akt.Naziv,
                Vreme: akt.Vreme,
                Vrsta: akt.Vrsta,
                UrlVeze: akt.UrlVeze
            ));
        }

        return rezultat;
    }
}