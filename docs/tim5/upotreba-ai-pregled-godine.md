# Upotreba alata veštačke inteligencije – ST-004/ST-005 trajno čuvanje i pregled godine (Nikola Gligić, tim 5)

## Alat

Claude (Anthropic), korišćen kao asistent u razgovoru. AI nije imao pristup mom GitHub repozitorijumu; kod sam slao kao arhivu i delove, a AI je predloge proveravao na kopiji projekta. Sve izmene sam unosio ručno u Visual Studiju, a build, testove, demo i commit-ove radio sam sam na svom računaru.

## Za šta je AI korišćen

- **Trajno čuvanje (SQLite):** predlog šeme baze (tabele, UNIQUE, strani ključevi, CHECK, parcijalni indeks), `SqliteStore`, tri repozitorijuma (godine, izvođenja, angažovanja), `PersistenceDemo` (`--demo-baza`) i testovi (`SqlitePersistenceTests`).
- **Izbor SQLite umesto EF Core i JSON-a:** AI je predložio i obrazložio alternative; odluku sam prihvatio nakon što sam razumeo razlike (proveri).
- **Dokumentacija:** nacrt ADR-0007, ER modela, README sekcija, opisa PR-ova.
- **Pregled akademske godine (kartica ST-004):** predlog metode `ListByYearAsync` (InMemory i SQLite), `GetAcademicYearOverviewHandler`, `AcademicYearOverviewText` i testova.
- **Git i proces:** uputstva za grane, rešavanje konflikta u `Program.cs`, spajanje `main`, pisanje komentara za review tuđeg PR-a.
- **Priprema za odbranu:** objašnjenja koda, modela podataka i mogućih pitanja.

## Šta sam ja radio i proveravao

- Svaki predlog sam uneo ručno, pokrenuo `dotnet build` i testove (`dotnet test`), pokrenuo demo i tek tada commit-ovao.
- Pročitao sam kod koji je AI predložio i učio sam ga dok ga nisam mogao samostalno da objasnim (model podataka, `TryAddAsync`, `INSERT OR IGNORE`, `LabelKey`, zašto su pravila u bazi).
- Rešio sam konflikt u `Program.cs` pri spajanju `main`, ispravio smoke test posle spajanja i uskladio izmene sa timom (Sara, Andrej).
- Pregledao sam i spojio PR-ove #186 i #187 i ostavio review na tuđem PR-u.
- Odluke o obimu (šta ostaje van moje celine, npr. povezivanje u Api) donete su u dogovoru sa timom.

## Greške AI-ja koje sam uočio i ispravio

- Prvi predlog je koristio `SqliteDataReader` u metodi koja zapravo dobija `DbDataReader`; build je javio grešku, ispravljeno.
- Prvi predlog repozitorijuma je imao `throw` i `try/catch`, što krši ADR-0006 (Result umesto izuzetaka). Uklonjeno u PR-ovima #195 i #200 (duplikat se odbija u SQL-u preko `INSERT OR IGNORE`, nepostojeća godina preko `WHERE EXISTS`).
- AI je u dokumentaciji naveo pogrešan broj testova (25 umesto 23); ispravljeno prebrojavanjem `[Test]` metoda.
- Posle spajanja sa `main` pao je `St004DemoSmokeTests` (očekivao 2, demo ima 7 odbijenih koraka); uskladio sam test sa koleginicom.
- Predložena komanda `Tests.exe` više ne postoji posle promene `Tests.csproj` na `main`; koristim `dotnet test`.
- Novi test fajl za pregled godine koristio je `Domain.Common.Result` i pao na `CS0234` zbog sukoba sa folderom `Tests.Domain`; ispravljeno dodavanjem `using Domain.Common`.
- AI je jednom netačno rekao ko je odobrio PR #186; proverio sam na GitHub-u i ispravio.


## Završni sprint – povezivanje API-ja sa SQLite bazom

Za završni sprint korišćen je ChatGPT sa pristupom
za čitanje GitHub repozitorijuma.

AI je korišćen za:

- Uklanjanje nullable povratnih vrednosti iz
  IAcademicYearRepository i prilagođavanje handlera.
- Prelazak imenika nastavnika na ListByIdAsync.
- Podešavanje zajedničke putanje do SQLite baze.
- Proveru integriteta baze preko SQLite povratnih kodova.
- Registraciju SQLite repozitorijuma u API-ju.
- Pripremu testova trajnosti podataka i izolaciju testne baze.

Sve izmene sam unosio ručno u Visual Studiju.
Samostalno sam pokretao build, testove i API.

Tokom rada ispravljena je propuštena referenca na
GetByIdAsync u testovima i greška vezana za izbor
appsettings konfiguracionog fajla.

Pri inicijalizaciji baze greške se vraćaju kroz Result.
Nisu uvedene throw naredbe niti try/catch blokovi.

Zajednička inicijalizacija početnih podataka i ConsoleUi
usklađeni su sa Sarom.


### Dodatne aktivnosti u ovom sprintu

- Povezivanje Api-ja sa zajedničkom SQLite bazom.
- Usklađivanje inicijalizacije baze sa implementacijom Tim5Database.
- Povezivanje početnih akademskih podataka sa korisničkim nalozima.
- Provera predloga AI-ja prema pravilima projekta, uz korišćenje Result obrasca.
- Provera kompatibilnosti izmena sa radom ostalih članova tima.

[Pravila za rad uz AI](pravila-za-ai.md)
