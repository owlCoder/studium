# Pokretanje i provera ST-031 i ST-032

Uputstvo za pokretanje termina nastave (ST-031) i evidencije prisustva (ST-032) na svom računaru. Aplikacija nema korisnički interfejs za ovaj deo: radi se preko HTTP zahteva, a za probu postoji skripta koja ih šalje redom.

## 1. Šta treba instalirati

- **.NET 8 SDK.** Provera: `dotnet --list-sdks` mora da prikaže red koji počinje sa `8.0.`.
- **Git**, za kloniranje repozitorijuma.
- Za skriptu: na Windows-u PowerShell (već postoji), na macOS-u i Linux-u `bash` i `curl` (već postoje).

Sve komande ispod se kucaju **u korenu repozitorijuma** (folder u kome je `Solution.sln`).

## 2. Preuzimanje, build i testovi

```bash
git clone https://github.com/owlCoder/studium.git
cd studium
dotnet build Solution.sln
dotnet test Solution.sln
```

`dotnet test` pokreće sve testove repozitorijuma; očekuje se `Failed: 0`. Testovi ST-031 i ST-032 su u folderima `tests/Tests/Domain/Attendance`, `tests/Tests/Application/Attendance`, `tests/Tests/Infrastructure/TeachingSessions`, `tests/Tests/Infrastructure/Attendance`, `tests/Tests/Api/TeachingSessions` i `tests/Tests/Acceptance` (`St031AcceptanceTests`, `St032AcceptanceTests`, `ApiFlow`).

## 3. Najkraća provera, bez servera: konzolni scenario

```bash
dotnet run --project src/ConsoleUi -- st-031-032
```

Prva linija je `STUDIUM | KT1 scenario (ST-031 + ST-032)`. Scenario redom odbija termin koji se završava pre početka, pravi termin, označava ga kao održan, prikazuje spisak podobnih, unosi prisustvo, pokazuje da student bez unosa ostaje `Neevidentirano` (ne `Odsutan`) i odbija unos na otkazan termin.

## 4. Provera kroz aplikaciju (HTTP API)

Potrebna su **dva prozora terminala**: u prvom radi aplikacija, iz drugog se šalju zahtevi.

### 4.1 Prvi prozor: pokretanje aplikacije

```bash
dotnet run --project src/Api --urls http://localhost:49701
```

Sačekati red `Application started`. Prozor ostaviti otvoren: u njemu se ne kuca ništa, aplikacija radi dok se ne pritisne `Ctrl+C`.

Iznad tog reda aplikacija ispisuje tri **demo tokena** (samo u okruženju Development, koje je podrazumevano pri `dotnet run`). Tokeni su novi pri svakom pokretanju:

```
Demo token sesije studenta (samo Development): ...
Demo token sesije nastavnika (samo Development): ...
Demo token sesije asistentkinje (samo Development): ...
```

| Token | Ko je | Šta sme kod nas |
|---|---|---|
| nastavnik | odgovorni nastavnik na ERS 2026/27 | sve: unos termina, održan/otkazan, spisak, prisustvo |
| student | student grupe V1 | ništa ne menja (403); vidi samo termine dana |
| asistentkinja | uklonjena sa ERS-a | 403, jer više nije angažovana na tom izvođenju |

`--urls http://localhost:49701` pokreće aplikaciju samo preko HTTP-a. Bez toga se pokreće i HTTPS (`https://localhost:49700`), za koji .NET traži razvojni sertifikat; ako on nije podešen, aplikacija ne može da se pokrene. Iz Visual Studija (projekat `Api`, F5) aplikacija radi na oba porta, pa i tada važi adresa `http://localhost:49701`.

### 4.2 Drugi prozor: skripta sa 12 koraka

Windows (PowerShell):

```powershell
powershell -ExecutionPolicy Bypass -File docs\st-031-032\demo-st-031-032.ps1
```

macOS i Linux (ili Git Bash na Windows-u):

```bash
bash docs/st-031-032/demo-st-031-032.sh
```

Skripta prvo traži da se nalepe token nastavnika i token studenta iz prvog prozora. Zatim posle svakog `Enter` šalje jedan zahtev i ispisuje status i odgovor:

| Korak | Šta se radi | Očekivano |
|---|---|---|
| 1 | nastavnik unosi vežbe za V1, 07.12.2026. od 10:00 do 11:30 | 201, stanje `Planiran` |
| 2 | student pokušava da unese termin | 403 |
| 3 | nastavnik unosi termin koji se završava pre početka | 400 sa porukom |
| 4 | spisak za prisustvo termina koji još nije održan | 409 |
| 5 | nastavnik označava termin kao održan | 200, stanje `Odrzan` |
| 6 | spisak za prisustvo | 200, svi `Neevidentirano` |
| 7 | nastavnik upisuje studentu `Prisutan` uz napomenu | 200 |
| 8 | student pokušava sam sebi da upiše prisustvo | 403 |
| 9 | spisak posle unosa | 200, jedan unet, ostali `Neevidentirano` |
| 10 | otkazivanje održanog termina | 409 |
| 11 | termini izabranog dana | 200 |
| 12 | zahtev bez prijave | 401 |

### 4.3 Trajno čuvanje

U okruženju Development termini i prisustvo se čuvaju u `src/Api/App_Data/st-031-032/termini.json` i `prisustvo.json` ([ADR-0006](../adr/0006-st-031-032-json-skladiste.md)). Provera: ugasiti aplikaciju (`Ctrl+C`), ponovo je pokrenuti i ponovo pokrenuti skriptu sa novim tokenima; u koraku 11 vide se i termini iz prethodnog pokretanja.

Za probu od početka dovoljno je obrisati ta dva fajla dok aplikacija ne radi.

## 5. Ručni zahtevi (bez skripte)

Svi zahtevi nose zaglavlje `Authorization: Bearer <token>`. Demo podaci:

| Podatak | Identifikator |
|---|---|
| izvođenje ERS 2026/27 | `33333333-0000-0000-0000-000000000001` |
| grupa V1 | `77777777-0000-0000-0000-000000000001` |
| grupa V2 | `77777777-0000-0000-0000-000000000002` |
| student iz V1 | `aaaaaaaa-0000-0000-0000-000000000001` |

Primer sa `curl` (na Windows-u `curl.exe`):

```bash
curl -X POST http://localhost:49701/sessions \
  -H "Authorization: Bearer <token nastavnika>" \
  -H "Content-Type: application/json" \
  -d '{"kind":"Vezbe","offeringId":"33333333-0000-0000-0000-000000000001","groupId":"77777777-0000-0000-0000-000000000001","startsAt":"2026-12-07T10:00:00","endsAt":"2026-12-07T11:30:00","location":"Ucionica 101"}'
```

Odgovor sadrži `id` termina, koji se koristi u ostalim zahtevima. Spisak svih endpointa sa razlozima odbijanja je u [izveštaju sprinta 4](izvestaj-sprint-4.md#endpointi), a spisak za prisustvo je detaljno opisan u [api-spisak-za-prisustvo.md](api-spisak-za-prisustvo.md).

## 6. Česti problemi

| Problem | Rešenje |
|---|---|
| `Unable to configure HTTPS endpoint` ili prozor sa greškom pri pokretanju | pokrenuti sa `--urls http://localhost:49701` (odeljak 4.1) |
| u prvom prozoru ne može ništa da se kuca | tako i treba: tu radi aplikacija; skripta se pokreće u drugom prozoru |
| skripta javlja „Aplikacija ne odgovara” | aplikacija nije pokrenuta ili je pokrenuta na drugom portu |
| svi zahtevi daju 401 | token nije nalepljen ceo, ili je iz prethodnog pokretanja (tokeni se menjaju pri svakom pokretanju) |
| `Address already in use` / port je zauzet | aplikacija već radi u nekom drugom prozoru; ugasiti je |
| PowerShell odbija da pokrene skriptu | pokretati tačno komandom iz 4.2 (`-ExecutionPolicy Bypass`) |

## Ograničenja

- Izvođenja, grupe, članstvo u grupama i angažovanja nastavnika su **demo podaci** dok timovi ST-005, ST-006 i ST-019 ne obezbede prave (issue-i #107 i #108).
- Nema korisničkog interfejsa za ovaj deo; rad je moguć samo preko HTTP zahteva.
