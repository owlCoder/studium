# STUDIUM

**STUDIUM** je studentski projekat iz predmeta **Elementi razvoja softvera (ERS)**, Fakultet tehničkih nauka, Univerzitet u Novom Sadu. Cilj je razvoj informacionog sistema za podršku nastavi i studentskom radu.

Polazni dokument projekta je specifikacija sa funkcionalnim zahtevima **ST-001–ST-100**. Ona definiše očekivano ponašanje, poslovna pravila i primere. Kod iz ovog repozitorijuma **nije kompletna implementacija** specifikacije.

## Šta je pripremljeno

Početni šablon, napravljen po uzoru na nastavni primer Logger–Blogger, sadrži:

| Projekat | Odgovornost |
| --- | --- |
| `Domain` | Domenski entiteti i invarijante; ne zavisi od drugih projektnih slojeva |
| `Application` | Slučajevi upotrebe, portovi (interfejsi) i izlazni modeli |
| `Infrastructure` | Tehničke implementacije portova; na početku memorijski adapter |
| `Api` | Minimalni HTTP ulaz i composition root |
| `ConsoleUi` | Jednostavan konzolni ulaz za demonstraciju istog slučaja upotrebe |
| `Tests` | NUnit/Moq testovi domena, aplikacionog sloja i adaptera |

Priloženi **demo katalog predmeta** prikazuje tok `API/ConsoleUi → Application → Domain` i korišćenje interfejsa umesto zavisnosti od konkretne infrastrukture. Endpoint `/demo/courses` i demo podaci služe za demonstraciju čitanja kataloga i nisu kompletna implementacija ST-003. Izmena predmeta implementirana je kroz zaseban aplikacioni slučaj upotrebe i API endpoint, dok se podaci čuvaju u memorijskom repozitorijumu, bez trajne baze podataka.

### Izmena predmeta i zaključavanje oznake (ST-003)

Administrator može da izmeni naziv i opis postojećeg predmeta. Promena oznake predmeta nije dozvoljena ako predmet ima aktivna izvođenja. Oznaka i naziv se validiraju, a oznaka se normalizuje uklanjanjem suvišnih razmaka i pretvaranjem u velika slova. Poslovna pravila implementirana su u `Domain/Courses/Course.cs`, a provera aktivnih izvođenja izdvojena je kroz interfejs `ICourseOfferingLookup`, koji sadrži metodu `HasActiveOfferings(Guid courseId)`. Za testiranje je napravljena lažna implementacija `FakeCourseOfferingLookup`, a u aplikaciji se koristi memorijska implementacija `InMemoryCourseOfferingLookup`. Aplikacioni sloj sadrži `UpdateCourseCommand` i `UpdateCourseHandler`, koji obrađuju zahtev za izmenu i koriste `ICourseRepository` za pronalaženje i ažuriranje predmeta. Memorijska implementacija repozitorijuma je `InMemoryCourseRepository`; ista instanca služi i kao `ICourseReader`, pa `GET /demo/courses` prikazuje izmene nastale preko `PUT` zahteva. Podaci se čuvaju samo u memoriji, bez trajne baze podataka. Izmena je dostupna kroz `PUT /courses/{courseId}`. Endpoint proverava administratorska ovlašćenja i vraća odgovarajuće HTTP statuse za uspešnu izmenu i odbijene zahteve, uključujući neispravne podatke, nedovoljna ovlašćenja, nepostojeći predmet i zauzetu oznaku. Testovi proveravaju domenska pravila, aplikacioni slučaj upotrebe i ponašanje API-ja. Ručna provera endpointa može se izvršiti pomoću zahteva iz datoteke `ST003.http`.

### Početna strana sa karticama predmeta (ST-007, US-7.7)

`GET /` otvara početnu stranu (`src/Api/wwwroot`). Student posle unosa tokena sesije vidi kartice svojih predmeta (naziv i akademska godina) iz zaštićenog `GET /pocetna`. U Development okruženju API pri pokretanju ispisuje demo token studenta. Detalji, dijagram toka i testovi: [docs/2/us-7.7-kartice-izvodjenja.md](docs/2/us-7.7-kartice-izvodjenja.md), odluka: [ADR-0004](docs/adr/0004-web-prikaz-pocetne-strane.md).

### Registar podržanih funkcija (ST-007, US-7.6)

Sistem vodi listu podržanih vrsta aktivnosti (obaveštenje, materijal, zadatak) i funkcionalnih oblasti, kako početni pregled ne bi prikazivao veze ka funkcijama koje ne rade. Lista je u `src/Infrastructure/Dashboard/SupportedFeatures.cs`, a pravila u `src/Domain/Dashboard/FeatureRegistry.cs`. Nepodržana vrsta aktivnosti se ne broji u otvorenim aktivnostima (US-7.3) i nema vezu na početnoj strani (US-7.4, US-7.10). `GET /features` vraća podržane vrste i oblasti, a `GET /features/activity-types/{vrsta}` proverava da li je vrsta podržana; isti spisak ispisuje i konzolna aplikacija (`dotnet run --project src/ConsoleUi -- st-007`). Testovi: `tests/Tests/Domain/Dashboard`, `tests/Tests/Application/Dashboard`, `tests/Tests/Infrastructure/Dashboard`.

### Servis početnog pregleda (ST-007, US-7.4)

Jedan servis, `GetHomeOverviewHandler`, sastavlja ceo početni pregled iz izvornih evidencija: izvođenja iz US-7.1 i US-7.2, broj otvorenih aktivnosti iz US-7.3 i veze prema registru podržanih funkcija (US-7.6). Servis nema keš ni sopstvene kopije članstva, rokova i stanja, pa svaki zahtev ponovo čita izvore. Zaštićeni `GET /pocetna` vraća JSON sa listama `teaching` („Predajem”) i `enrolled` („Upisan sam”); bez važeće sesije vraća 401. Kod: `src/Application/Home`, endpoint u `src/Api/Home/HomeEndpoints.cs`. Testovi: `tests/Tests/Application/Home/GetHomeOverviewHandlerTests.cs` (spajanje US-7.1–7.3, isto izvođenje samo jednom, drugi poziv ponovo čita izvor, prazan pregled, prazan ID).

### Veze ka sadržaju i obavezama (ST-007, US-7.10)

Kartica na početnoj strani ima vezu ka stranici izvođenja, ka podržanim delovima predmeta i ka svakom otvorenom zadatku (`openTasks` u `GET /pocetna`). Šta je otvoreno odlučuje isto pravilo kao bedž (US-7.3, US-7.9), a vezu pravi registar (US-7.6), pa nacrt i nepodržane funkcije nemaju vezu. Ovlašćenje se proverava i pri otvaranju veze, ne samo pri prikazu: `GET /offerings/{id}`, `/offerings/{id}/{deo}` i `/offerings/{id}/assignments/{zadatakId}` vraćaju 404 za tuđ predmet i za nacrt koji otvara student, a 401 bez sesije. Kod: `src/Application/Home` (`OpenTaskLinkReader`, `CheckContentAccessHandler`), `src/Api/Home/HomeEndpoints.cs` i `src/Api/wwwroot/js/offering-links.js`. Testovi: `tests/Tests/Application/Home` (`OpenTaskLinkReaderTests`, `HomeOverviewOpenTaskLinksTests`, `CheckContentAccessHandlerTests`), `tests/Tests/Api/ContentLinkEndpointTests.cs` i `tests/Web/offering-links.test.mjs`. Ručna provera: u Development okruženju ERS ima jedan objavljen zadatak i jedan nacrt; demo student vidi vezu samo ka objavljenom, a klik na vezu ispisuje šta je otvoreno.

### Testovi prihvatanja početnog pregleda (ST-007, US-7.12)

Automatski testovi prihvatanja (`tests/Tests/Acceptance`) proveravaju ceo početni pregled nad pravim komponentama US-7.1–7.10 i kroz zaštićeni `GET /pocetna`: student iz dva predmeta sa jednim otvorenim zadatkom vidi oba predmeta i vezu ka zadatku, promena roka se vidi već pri sledećem zahtevu, odgovor se ne kešira i meri se vreme odgovora za korisnika sa 10 izvođenja. Podaci u testovima su sintetički. Pokretanje samo testova prihvatanja:

```bash
dotnet test Solution.sln --filter "TestCategory=Acceptance" --logger "console;verbosity=detailed"
```

Rezultati izvršavanja i merenja: [docs/2/us-7.12-testovi-prihvatanja.md](docs/2/us-7.12-testovi-prihvatanja.md).

## Preduslovi

- .NET **8 SDK** (`dotnet --version`)
- Git
- Visual Studio / Visual Studio Code / Rider ili terminal

## Prvo pokretanje

```bash
git clone https://github.com/owlCoder/studium.git
cd studium
dotnet restore Solution.sln
dotnet build Solution.sln --configuration Release
dotnet test Solution.sln --configuration Release
dotnet run --project src/ConsoleUi
dotnet run --project src/Api
```

Poslednje dve komande pokreću alternativne ulaze; nisu potrebne istovremeno. API ispisuje adresu u terminalu. Proveriti `GET /health` i demonstracioni `GET /demo/courses`.

## KT1 scenario (ST-031 i ST-032)

```bash
dotnet run --project src/ConsoleUi -- st-031-032
```

Komanda pokreće scenario kontrolne tačke: odbijen termin koji se završava pre početka, kreiranje termina, označavanje kao Održan, spisak podobnih studenata, unos prisustva i prikaz da student bez unosa ostaje `Neevidentirano` (ne `Odsutan`), kao i odbijanje unosa na otkazan termin.

### Provera oba scenarija

1. `dotnet run --project src/ConsoleUi` → prva linija je `STUDIUM | Demonstracija čitanja kataloga (nije ST-003)` i ispisuje listu predmeta.
2. `dotnet run --project src/ConsoleUi -- st-031-032` → prva linija je `STUDIUM | KT1 scenario (ST-031 + ST-032)`, a u koraku 6 Marko ima stanje `Neevidentirano`.

## KT2 scenario (ST-011 / US-01)

U prvom PowerShell terminalu, iz korena repozitorijuma, pokreni API i ostavi ga da radi:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/Api --configuration Release -- --urls http://127.0.0.1:5098
```

U drugom terminalu pokreni konzolnu formu:

```powershell
dotnet run --project src/ConsoleUi --configuration Release -- st-011
```

1. Unesi prikazani ID izvođenja ERS. Opcijama `1`–`4` unesi naziv `Domaći zadatak`, opis, uputstvo i rok `15.01.2027 18:30 +01:00`.
2. Ponovo izaberi `1` i promeni naziv u `Domaći zadatak 1`. Proveri da se izmenjeni naziv i ostale vrednosti vide u formi.
3. Izaberi `5` za čuvanje. Konzola ispisuje `Nacrt je sačuvan. ID zadatka:` i identifikator koji je vratio API.
4. Ponovo pokreni konzolnu formu, izaberi prikazani ID izvođenja OIB, unesi naziv i potvrdi opcijom `5`. Demo nastavnik je angažovan na ERS-u, pa za OIB API vraća `403 Forbidden`, a konzola prikazuje poruku o nedozvoljenom pristupu.

Za proveru grešaka probaj da potvrdiš prazan naziv ili da posle važećeg roka uneseš `31.02.2027 18:30 +01:00`. Forma ostaje otvorena i možeš da nastaviš unos. Opcija `0` prekida unos bez slanja zahteva.

Scenario koristi demo prijavu i memorijsko čuvanje. Nacrti se gube kad se API zaustavi. [Dijagrami arhitekture i toka podataka za US-01](docs/tim14/st-011-us-01-kt2.md)

## Kako nastaviti

1. Pročitati [specifikaciju i mapiranje zahteva](docs/requirements/README.md) i odabrati dodeljeni zahtev ST-xxx.
2. Opisati poslovna pravila i kriterijume prihvatanja pre pisanja implementacije.
3. Odrediti granice: model u `Domain`, orkestracija u `Application`, implementacija zavisnosti u `Infrastructure`, ulaz u `Api` ili `ConsoleUi`.
4. Dodati testove za uspešne, granične i odbijene ishode; proveriti prava pristupa na nivou zapisa.
5. Raditi na grani `feature/<st-oznaka>-<opis>` i otvoriti Pull Request.
6. Za bitne projektantske odluke koristiti [ADR šablon](docs/templates/adr.md).

**Bezbednost:** početni šablon ne sadrži autentifikaciju, trajnu bazu niti produkcionu konfiguraciju. Ne izlagati ga internetu kao gotovu aplikaciju. Ne koristiti demonstracione vrednosti kao produkcione kredencijale.

## Dokumentacija

- [Uputstvo za doprinos](CONTRIBUTING.md)
- [Arhitektonske granice](docs/architecture.md)
- [ST-001–ST-100: indeks svih zahteva](docs/requirements/ST-INDEX.md)
- [Praćenje zahteva i kriterijumi prihvatanja](docs/requirements/README.md)
- [Vodič za prvi doprinos](docs/first-contribution.md)
- [Smernice za model podataka](docs/data-model-guidelines.md)
- [Predlog razvojnog toka prema oblastima ERS](docs/learning-path.md)
- [Pravila za AI agente](AGENTS.md)
- [ADR šablon](docs/templates/adr.md)

Materijali predmeta i detaljna projektna specifikacija predstavljaju izvor poslovnih zahteva; primeri u repozitorijumu služe isključivo za početnu organizaciju koda.

## Pokretanje

1. Kloniraj repozitorijum i otvori solution u Visual Studiju.
2. Instaliraj .NET 8 SDK (`dotnet --list-sdks` treba da prikaže liniju koja počinje sa `8.0.`).
3. Desni klik na projekat `ConsoleUi`, pa **Set as Startup Project**.
4. Pokreni sa **Ctrl+F5**.

Očekivani ispis polaznog demoa: naslov "STUDIUM | Demonstracija čitanja kataloga" i spisak predmeta (ERS, OIB). Program se završava sa kodom 0.

Testovi: **Test → Run All Tests** (NUnit, projekat `Tests`).

## Struktura rješenja

| Projekat | Uloga |
|---|---|
| `Domain` | Entiteti i pravila koja važe uvijek (validacija u konstruktoru) |
| `Application` | Servisi i interfejsi, provjera ovlašćenja |
| `Infrastructure` | Repozitorijumi i čuvanje podataka |
| `ConsoleUi` | Izvršni projekat, konzolni meniji |
| `Api` | Rezervisano za API sloj |
| `Tests` | NUnit testovi |

Svaka funkcionalna cjelina ima svoj folder u Domain, Application i Infrastructure
(npr. `Courses`). Novi kod ide u isti obrazac.

## Rad u Git-u

- Grane: `feature/st-XXX-opis-tim-5`, svaka osoba radi u svojoj grani.
- Ne commit-ovati direktno u `main`; za svaku izmjenu otvara se Pull Request.
- Prije rada: `git pull`.
- Ne commit-ovati lozinke ni `.env` fajlove.

## Tim 5: ST-004 i ST-005

Akademske godine i izvođenja predmeta (ST-004), te nastavnici i saradnici na
predmetu (ST-005).Plan, pravila i zavisnosti: [plan](docs/tim5/plan.md).
Dijagrami: [arhitektura](docs/tim5/dijagram-arhitekture.drawio.png), [tok podataka](docs/tim5/dijagram-toka-podataka.drawio.png).

## ST-004: akademske godine i izvođenja predmeta (tim 5)

Delimična in-memory implementacija. Nije kompletan ST-004 (videti *Ograničenja*).

### Pokretanje ST-004 demoa

```bash
dotnet run --project src/ConsoleUi -- --demo-st004  # godina, izvođenje i odbijeni pokušaji
dotnet run --project src/ConsoleUi -- --demo-godine # akademske godine
dotnet run --project src/ConsoleUi -- --sve         # oba scenarija
```

U Visual Studio-u: desni klik na `ConsoleUi` → *Properties* → *Debug* → *Command line arguments* (npr. `--demo-st004`).

### Urađeno

**KT1**
- Domain: `AcademicYear`, `CourseOffering`, `OfferingState`
- Application: kreiranje, pregled, pretraga i izmena akademskih godina; kreiranje izvođenja
- Infrastructure: `InMemoryAcademicYearRepository`, `InMemoryCourseOfferingRepository` (atomarno dodavanje uz `lock`)
- Dijagrami arhitekture i toka podataka

**KT2**
- Povezivanje sa ST-002: izvođenje može otvoriti samo administrator (`UserContext`, `UserRole`)
- Povezivanje sa ST-003: `InMemoryCourseOfferingRepository` implementira `ICourseOfferingLookup`
- Povezivanje sa ST-006: novi interfejs `IOfferingStateReader` (postojanje i stanje izvođenja)
- ConsoleUi: ST-004 demo se bira argumentom; neočekivana greška vraća izlazni kod 1
- Testovi: `IntegrationContractsTests`, `OfferingAuthorizationTests`
- Ažurirani dijagram arhitekture i DFD

### Poslovna pravila

- Oznaka akademske godine je obavezna, bez razmaka na krajevima i jedinstvena bez obzira na velika i mala slova.
- Početak godine prethodi završetku; izmena zadržava isti Id.
- Izvođenje je jedinstveno za par (predmet, akademska godina); deaktiviran predmet ne može dobiti novo izvođenje.
- Izvođenje može otvoriti samo prijavljen administrator.
- Stanja izvođenja idu samo unapred: U pripremi → Aktivno → Završeno.
- Odbijena operacija ne menja prethodno važeće stanje.

### Integracija sa drugim delovima

| Deo | Smer | Interfejs | Status |
| --- | --- | --- | --- |
| ST-002 prijava i uloge | ST-004 koristi | `UserContext`, `UserRole` | povezano |
| ST-003 katalog predmeta | ST-004 koristi | `ICourseReader` (postojanje i `IsActive` predmeta) | povezano |
| ST-003 katalog predmeta | ST-003 koristi ST-004 | `ICourseOfferingLookup` (ima li aktivnih izvođenja) | povezano |
| ST-006 upis studenata | ST-006 koristi ST-004 | `IOfferingStateReader` (stanje izvođenja) | povezano |
| ST-005 nastavnici | ST-005 koristi ST-004 | `CourseOffering.Id` | u toku |

### Ograničenja

- Promena stanja (P3) i pregled izvođenja (P4) su planirani, još nisu implementirani.
- Podaci se čuvaju samo u memoriji; `lock` važi unutar jednog procesa. Trajna baza mora imati unique ograničenje nad oznakom godine i nad parom (CourseId, AcademicYearId).
- Svojstvo `IsArchived` postoji, ali arhiviranje (ST-091) nije implementirano.

### Dijagrami

- Izvođenja: [arhitektura](docs/st-004-arhitektura.drawio.png) ([izvor](docs/st-004-arhitektura.drawio)), [tok podataka (DFD)](docs/st-004-dfd.drawio.png) ([izvor](docs/st-004-dfd.drawio))
- Akademske godine: [arhitektura](docs/5/st-004-akademske-godine-arhitektura.png) ([izvor](docs/5/st-004-akademske-godine-arhitektura.drawio)), [tok podataka (DFD)](docs/5/st-004-akademske-godine-dfd.png) ([izvor](docs/5/st-004-akademske-godine-dfd.drawio))


### Javni ugovori (šta ST-004 nudi drugima)

| Ugovor | Ko ga koristi | Šta vraća |
| --- | --- | --- |
| `ICourseOfferingLookup.HasActiveOfferings(courseId)` | ST-003 | da li predmet ima izvođenje u stanju Aktivno |
| `IOfferingStateReader.GetStateAsync(offeringId)` | ST-006 | stanje izvođenja ili `null` ako ne postoji |
| `CourseOffering.Id` | ST-005, ST-006 | identifikator izvođenja |

### Dokumenti

- [ADR-0006: Result umesto izuzetaka](docs/adr/0006-result-umesto-izuzetaka.md)
- [Upotreba AI alata (ST-004 izvođenja)](docs/tim5/upotreba-ai-st004.md)
- [Plan tima 5](docs/tim5/plan.md)
| `Api` | Rez