# US-7.3 i US-7.9 Otvorene aktivnosti i bedž (ST-007, Sprint 1 i 2)

Student za svako izvođenje na koje je upisan vidi koliko ima otvorenih obaveza, kao bedž na kartici predmeta.

| Kriterijum | Gde je urađeno | Test |
| --- | --- | --- |
| Pravilo otvorene aktivnosti na jednom mestu: objavljena, podržana vrsta (US-7.6), rok u budućnosti, bez važeće predaje | `src/Domain/Activities/OpenActivityRule.cs` | `tests/Tests/Domain/Activities/OpenActivityRuleTests.cs` |
| Broj otvorenih aktivnosti po izvođenju, bez keša (svaki zahtev ponovo čita izvore) | `src/Application/Activities/OpenActivityCounter.cs` | `OpenActivityCounterTests.cs` (predaja menja broj sa 1 na 0, drugi poziv ponovo čita izvor) |
| Pojedinačni (produžen) rok studenta važi umesto zajedničkog (ST-015) | `OpenActivityRule.EffectiveDeadline`, `IIndividualDeadlineReader` | `IndividualDeadlineRuleTests.cs`, `OpenActivityCounterIndividualDeadlineTests.cs` (produžen rok vraća zadatak u otvorene) |
| Bedž sa brojem i ispravnim oblikom reči; bez bedža kada je broj 0 | `src/Api/wwwroot/js/offering-card.js` (`openActivitiesLabel`, `badgeCount`), `css/pocetna.css` | `tests/Web/offering-card-badge.test.mjs` |
| Očekivani neuspeh bez izuzetaka i bez `null` | brojač vraća `Result<int>` sa kodom iz `OpenActivityErrorCodes`; skladište (`JsonActivityStore`, u testovima i `InMemoryActivityStore`) vraća `Result` | `CountOpenAsync_When...`, `JsonActivityStoreTests.cs`, `InMemoryActivityStoreTests.cs`, `tests/Tests/Architecture/OpenActivitiesConventionsTests.cs` |

## Tok podataka

```mermaid
sequenceDiagram
    participant H as US-7.4 GetHomeOverviewHandler
    participant C as OpenActivityCounter
    participant S as Izvori (aktivnosti, predaje, pojedinačni rokovi)
    participant R as OpenActivityRule + registar (US-7.6)
    participant K as Kartica (offering-card.js)

    H->>C: CountOpenAsync(studentId, offeringId)
    alt prazan ID ili otkazan zahtev
        C-->>H: Result neuspeh (StudentRequired / OfferingRequired / RequestCancelled), vrednost 0
    else ispravan zahtev
        C->>S: čita aktivnosti, predaje i rokove studenta
        S-->>C: podaci iz izvora (bez keša)
        C->>R: koje su aktivnosti otvorene u ovom trenutku
        R-->>C: broj otvorenih
        C-->>H: Result uspeh sa brojem
    end
    H-->>K: openActivities u GET /pocetna
    K-->>K: broj > 0 → bedž, broj 0 → bez bedža
```

## Zavisnosti

- **Na šta se US-7.3 i US-7.9 (Svetislav) oslanjaju:** US-7.6 (registar podržanih vrsta, Milena), zajednički `Result` iz `src/Domain/Common` (ADR-0006), kartica izvođenja US-7.7 (Mateja).
- **Šta se nadovezuje:** US-7.4 (broj u `GET /pocetna`, Tamara), US-7.10 (veze ka otvorenim zadacima koriste isto pravilo, Tamara), US-7.12 (testovi prihvatanja, Milena).
- Zadaci i predaje dolaze iz adaptera ST-011 i ST-012 (`AssignmentActivityReader`, `AssignmentActivitySubmissionReader`, Uroš), registrovanih u `Program.cs`. Ostale aktivnosti, predaje i pojedinačni rokovi (ST-015) čuvaju se trajno u JSON fajlu `src/Api/App_Data/st-007/aktivnosti.json` (`JsonActivityStore`, `ActivitiesJsonFile`); ako fajla nema, pravi se pri pokretanju Api-ja. Brojač i pravilo nisu menjani ni pri priključivanju adaptera ni pri prelasku na JSON.

## Trajno skladište (JSON)

- Fajl `src/Api/App_Data/st-007/aktivnosti.json` ima tri tabele: `activities`, `submissions` i `individual_deadlines`. Putanja se može promeniti podešavanjem `Activities:JsonFilePath` (testovi koriste privremeni fajl).
- Migracija: ako fajla nema, pri pokretanju Api-ja pravi se fajl verzije 1 sa praznim tabelama. Postojeći fajl se ne dira.
- Fajl se čita pri svakom zahtevu, pa nema keša. Upis ide u privremeni fajl koji zatim zamenjuje ciljni.
- Fajl druge verzije ili bez neke od tabela se ne čita, a upis se odbija kodom `ActivitiesStorageUnavailable`, da se podaci koje skladište ne razume ne bi tiho prepisali. Red koji nije ispravan (npr. bez vrste aktivnosti) se preskače pri čitanju, ali ostaje u fajlu.
- Oštećen ili prazan JSON se hvata samo na granici prema fajlu (`catch (JsonException)` u `ActivitiesJsonFile.Load`, kao ADR-0005 za ST-009): fajl se tada ne čita, upis se odbija kodom `ActivitiesStorageUnavailable`, i nijedan izuzetak ne stiže do brojača ni do `/pocetna`. Prazni redovi u tabelama (`[null]`) se preskaču.
- Trenutno stanje: u aplikaciji je ovo skladište prazno, jer zadaci i predaje dolaze iz ST-011 i ST-012. Pojedinačni rok se može upisati samo za aktivnost koja postoji u ovom fajlu, pa za zadatke iz ST-011 produžen rok počinje da važi kada ST-015 uđe u `main` i njegov adapter se registruje za `IIndividualDeadlineReader`. Pravilo (`OpenActivityRule.EffectiveDeadline`) je za to već spremno i pokriveno testovima.

## Pokretanje demonstracije

```bash
dotnet run --project src/Api --environment Development
```

1. U logu kopirati demo token studenta i otvoriti adresu koju API ispiše.
2. Uneti token i kliknuti „Prijava”.
3. Kartica predmeta sa otvorenim zadatkom ima bedž sa brojem; kada se pređe mišem preko bedža, vidi se tekst npr. „1 otvorena obaveza”. Predmet bez otvorenih obaveza nema bedž.

## Testovi

```bash
dotnet test Solution.sln
node --test "tests/Web/*.test.mjs"
```

Obe komande moraju da prođu bez ijednog palog testa. C# testovi traže .NET 8 SDK, a JS testovi Node 22 i ne koriste npm pakete.
