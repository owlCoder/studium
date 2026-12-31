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

Priloženi **demo katalog predmeta** prikazuje tok `API/ConsoleUi → Application → Domain` i korišćenje interfejsa umesto zavisnosti od konkretne infrastrukture. Endpoint `/demo/courses` i demo podaci **nisu kompletna implementacija ST-003**: nema čuvanja u bazi, uređivanja predmeta, prijavljivanja korisnika niti provere ovlašćenja.

## Pretraga i prikaz predmeta (ST-003, tim 9)

Administrator može da pretraži katalog predmeta po oznaci i nazivu i da otvori detalje jednog predmeta (zaštita: [provera identiteta i ovlašćenja](docs/st-003-provera-pristupa.md)). Svaki ishod je `Result`: uspeh sa podacima ili neuspeh sa šifrom razloga, koju API prevodi u odgovarajući HTTP status.

### Pretraga predmeta

`GET /courses?query=ers` pretražuje katalog po oznaci i nazivu predmeta (bez razlike između velikih i malih slova) i vraća `Id`, `Code`, `Name`, `Description` i `IsActive`, sortirano po oznaci.

- Upit se trimuje; prazan ili izostavljen `query` vraća ceo katalog.
- Upit duži od 100 znakova (posle trimovanja) se odbija, a izvor podataka se ne poziva.
- Prazna lista rezultata je uspeh, a pad izvora podataka je neuspeh.
- Deaktiviran predmet se ne briše i prikazuje se sa `IsActive = false`, pa ranije evidencije ostaju sačuvane.

### Prikaz predmeta

`GET /courses/{id}` vraća detalje predmeta (`CourseDetails`). Predmet koji ne postoji vraća 404.

### Obrada grešaka

`SearchCoursesHandler` i `GetCourseHandler` ne prijavljuju neuspeh izuzetkom ni `null` vrednošću, nego vraćaju `Result` sa šifrom iz `CourseErrorCodes` (ADR-0006). `try/catch` postoji samo oko poziva izvora podataka (`ICourseReader`). Mapiranje u HTTP radi `CourseErrorResults`:

- `CourseNotFound` – 404 Not Found
- `QueryTooLong` – 400 Bad Request
- `CoursesUnavailable` – 500 Internal Server Error
- `RequestCancelled` – 499 (postojeća projektna konvencija)

Telo odgovora greške je `{ "error": "poruka", "code": "šifra" }`. Izmena predmeta (`PUT`) koristi zaseban `CourseUpdateErrorResults`.

### Čitanje iz zajedničkog skladišta

`InMemoryCourseStoreReader` implementira `ICourseReader` nad istim `InMemoryCourseStore` u koje upisuju kreiranje i izmena predmeta, pa se novokreiran predmet odmah vidi u pretrazi i prikazu. Pristup skladištu je pod zaključavanjem (`SyncRoot`), a čitanje vraća kopiju liste. Pri pokretanju se skladište puni demo predmetima ERS i OIB (`DemoData.CreateCourseStore()`), jer ih po istim identifikatorima koriste i druge celine.

### Ograničenja

- Podaci su samo u memoriji i gube se pri ponovnom pokretanju.
- Pretraga, prikaz i izmena traže `Authorization: Bearer <token>` aktivnog administratora (401 bez sesije, 403 za ostale uloge).
- Pretraga ne obuhvata opis predmeta, samo oznaku i naziv.

### Testiranje

Dodati su automatski testovi koji proveravaju:

- pretragu po oznaci i delu naziva, bez obzira na veličinu slova, uz trimovanje i sortiranje po oznaci
- ceo katalog za prazan upit, praznu listu kao uspeh i granicu dužine upita (100 prihvaćeno, 101 odbijeno bez poziva izvora)
- prikaz predmeta, nepoznat identifikator, deaktiviran predmet i `Guid.Empty`
- pad izvora (`CoursesUnavailable`) i otkazivanje zahteva (`RequestCancelled`), kao i razliku između otkazivanja i otkazanog tokena
- čitanje iz zajedničkog skladišta, uključujući da pretraga nalazi predmet kreiran posle pokretanja

Testovi: `tests/Tests/Application/SearchCoursesHandlerTests.cs`, `tests/Tests/Application/GetCourseHandlerTests.cs`, `tests/Tests/Infrastructure/InMemoryCourseStoreReaderTests.cs`.

### Ručna provera

Pokreni API i u drugom terminalu proveri odgovore. U `Development` okruženju API pri pokretanju ispisuje demo token sesije administratora:

```powershell
dotnet run --project src/Api --configuration Release -- --urls http://127.0.0.1:5098
```

```powershell
curl.exe -i -H "Authorization: Bearer <token>" "http://127.0.0.1:5098/courses"
curl.exe -i -H "Authorization: Bearer <token>" "http://127.0.0.1:5098/courses?query=ers"
curl.exe -i -H "Authorization: Bearer <token>" "http://127.0.0.1:5098/courses/11111111-1111-1111-1111-111111111111"
curl.exe -i -H "Authorization: Bearer <token>" "http://127.0.0.1:5098/courses/00000000-0000-0000-0000-000000000001"
```

Prva tri odgovora su 200, a poslednji je 404 sa šifrom `CourseNotFound`. Za 400 pošalji upit duži od 100 znakova. Bez zaglavlja `Authorization` svi odgovori su 401.

## Aktivacija i deaktivacija predmeta (ST-003, tim 9)

Administrator menja samo aktivnost kataloškog predmeta: oznaka, naziv i opis ostaju isti. Izvođenja se evidentiraju odvojeno i ove operacije ih ne dodiruju. Deaktivacija sprečava nova izvođenja (provera pri otvaranju izvođenja je deo ST-004), a aktivacija ih ponovo dozvoljava.

- Endpointi (samo Administrator): POST /courses/{id}/activate i POST /courses/{id}/deactivate.
- Deaktivacija traži eksplicitnu potvrdu u telu zahteva { "confirmed": true }. Bez nje se vraća 400 i ništa se ne menja.
- Odgovori: 200 { id, isActive, result } (Activated / AlreadyActive, odnosno Deactivated / AlreadyInactive), 400 bez potvrde, 401 bez prijave, 403 za ulogu koja nije Administrator, 404 za nepostojeći predmet.
- Ponovljen poziv je bezbedan: ne menja i ne čuva ništa.
- Demo: prijava kao admin; predmeti ERS i OIB su aktivni, BP je neaktivan. Stanje je u memoriji, restart ga vraća.

Gde je kod: src/Domain/Courses/Course.cs, src/Application/Courses/ActivateCourseHandler.cs, src/Application/Courses/DeactivateCourseHandler.cs, src/Application/Courses/ICourseStatusRepository.cs, src/Api/Courses/CourseEndpoints.cs. Testovi: tests/Tests/Domain/CourseActivationTests.cs, tests/Tests/Domain/CourseDeactivationTests.cs, tests/Tests/Application/ActivateCourseHandlerTests.cs, tests/Tests/Application/DeactivateCourseHandlerTests.cs.
### Testovi
- Domen: aktivnost se menja, a oznaka, naziv i opis ostaju isti (primer ERS).
- Handleri: svi ishodi (uspeh, već u traženom stanju, nepostojeći predmet, bez potvrde). Kad se ništa ne menja, ništa se ne čuva.
- Adapter: čitanje i čuvanje predmeta, vidljivost promene kroz pretragu.
### Testovi deaktivacije predmeta

Postojeći automatski testovi: 11 (4 u domenu i 7 u handleru). Označeni su kategorijama Pozitivan (6) i Negativan (5).

| Test | Kategorija | Šta proverava |
| Deactivate_MakesActiveCourseInactive | Pozitivan | Deaktivacija aktivnog predmeta ga čini neaktivnim. |
| Deactivate_ChangesOnlyActivity_CatalogRecordStaysIntact | Pozitivan | Menja se samo aktivnost; id, oznaka, naziv i opis ostaju isti. |
| Deactivate_ThenActivate_MakesCourseActiveAgain | Pozitivan | Posle deaktivacije predmet se može ponovo aktivirati. |
| Deactivate_OnAlreadyInactiveCourse_KeepsItInactive | Negativan | Deaktivacija već neaktivnog predmeta ne menja ništa. |
| HandleAsync_DeactivatesActiveCourse_AndSavesIt | Pozitivan | Handler deaktivira predmet i čuva ga tačno jednom. |
| HandleAsync_PreservesCatalogRecord_AndTouchesNothingElse | Pozitivan | Kataloški zapis ostaje isti; handler čita i čuva samo taj predmet (primer ERS). |
| Deactivate_ThenActivate_RestoresCourse_WithSameRecord | Pozitivan | Ceo ciklus nad memorijskim adapterom: isti zapis posle deaktivacije i aktivacije. |
| HandleAsync_WithoutExplicitConfirmation_ChangesNothing | Negativan | Bez potvrde (Confirmed = false) ništa se ne čita, ne menja ni čuva. |
| HandleAsync_ReturnsNotFound_WhenCourseDoesNotExist | Negativan | Nepostojeći predmet daje NotFound, bez čuvanja. |
| HandleAsync_DoesNotSave_WhenCourseIsAlreadyInactive | Negativan | Već neaktivan predmet daje AlreadyDeactivated, bez čuvanja. |
| HandleAsync_DoesNotSwallowRepositoryFailure | Negativan | Greška skladišta se ne guta; izuzetak ide dalje. |

Fajlovi: tests/Tests/Domain/CourseDeactivationTests.cs i tests/Tests/Application/DeactivateCourseHandlerTests.cs.

#### Pokretanje

powershell
dotnet test Solution.sln --filter "FullyQualifiedName~CourseDeactivationTests|FullyQualifiedName~DeactivateCourseHandlerTests" --logger "console;verbosity=detailed"

Očekivano: total: 11, failed: 0, succeeded: 11.

Samo pozitivni ili samo negativni scenariji:

powershell
dotnet test Solution.sln --filter "(FullyQualifiedName~CourseDeactivationTests|FullyQualifiedName~DeactivateCourseHandlerTests)&TestCategory=Pozitivan" --logger "console;verbosity=detailed"
dotnet test Solution.sln --filter "(FullyQualifiedName~CourseDeactivationTests|FullyQualifiedName~DeactivateCourseHandlerTests)&TestCategory=Negativan" --logger "console;verbosity=detailed"

Očekivano: 6 pozitivnih, odnosno 5 negativnih.

### Delimična ST-001 implementacija (Korisnički nalozi)

U okviru prvog sprinta, implementiran je deo funkcionalnosti **ST-001 (Korisnički nalozi)**. Implementacija striktno prati obrazac `Command → Handler → Repository → Domain` i ne narušava arhitektonske granice između slojeva.

**Šta je trenutno implementirano:**
*   **Kreiranje korisnika:** Implementiran je `CreateUserHandler` u `Application` sloju, koji omogućava kreiranje naloga sa imenom, prezimenom, korisničkim imenom i ulogom.
*   **Normalizacija i validacija:** Korisničko ime se automatski normalizuje (trim + mala slova). Sistem odbija kreiranje naloga sa praznim obaveznim poljima (ime, prezime, korisničko ime) bacanjem `ArgumentException`.
*   **Provera duplikata:** Onemogućeno je kreiranje naloga ako korisničko ime već postoji (provera je case-insensitive). U slučaju duplikata baca se `InvalidOperationException`.
*   **Email adresa:** Omogućen je opcioni unos i validacija email adrese, čija je logika izdvojena u `User.Email.cs` (partial klasa).
*   **Automatski testovi:** Dodati su testovi (`CreateUserHandlerTests`) koji pokrivaju uspešne scenarije, nevalidne unose, odbijanje duplikata, kao i test za paralelno kreiranje (thread-safety) koji osigurava da se u istom trenutku ne može kreirati više naloga sa istim korisničkim imenom.

**Ograničenje:** Autentifikacija, autorizacija, čuvanje u trajnoj bazi, kao i potpuna aktivacija naloga (slanje tokena, postavljanje lozinke) nisu deo ove faze. Endpoint za kreiranje korisnika nije izložen na API nivou, već je implementiran isključivo na nivou aplikacionog sloja (Application).
## Kreiranje i čuvanje predmeta (ST-003, tim 9)

Implementirana je funkcionalnost kreiranja novih predmeta i njihovog čuvanja u zajedničkom memorijskom skladištu, u skladu sa zahtevom ST-003. Funkcionalnost omogućava kreiranje predmeta sa oznakom, nazivom i opisom, uz proveru ispravnosti podataka i jedinstvenosti oznake.

### Kreiranje predmeta

Kreiranje predmeta realizovano je kroz aplikacioni slučaj upotrebe koji obuhvata:

- `CreateCourseCommand` – ulazni objekat koji sadrži oznaku (`Code`), naziv (`Name`) i opis (`Description`) predmeta.
- `CreateCourseHandler` – obrađuje zahtev za kreiranje predmeta, formira novi domenski entitet `Course`, proverava da li oznaka već postoji i prosleđuje predmet repozitorijumu radi čuvanja.
- `ICourseCreationRepository` – interfejs koji definiše operacije provere postojanja predmeta prema oznaci i dodavanja novog predmeta.

Domenski entitet `Course` proširen je atributima `Description` i `IsActive`, kao i konstruktorom koji omogućava inicijalizaciju predmeta sa opisom. Prilikom kreiranja, oznaka se normalizuje uklanjanjem suvišnih razmaka i pretvaranjem slova u velika, dok se naziv i opis oslobađaju suvišnih razmaka.

Prilikom kreiranja proverava se da li su oznaka i naziv ispravni i da li već postoji predmet sa istom oznakom. Kreiranje se odbija ukoliko podaci nisu ispravni ili je oznaka već zauzeta.

### Čuvanje predmeta

Za čuvanje predmeta implementirano je privremeno memorijsko skladište:

- `InMemoryCourseStore` – zajedničko skladište predmeta zasnovano na strukturi `Dictionary<Guid, Course>`, gde se predmeti identifikuju pomoću jedinstvenog identifikatora.
- `InMemoryCourseCreationRepository` – implementacija interfejsa `ICourseCreationRepository`, zadužena za proveru postojanja i dodavanje predmeta u skladište.

Skladište je registrovano kao **Singleton** putem Dependency Injection mehanizma, čime se obezbeđuje da različite instance repozitorijuma koriste iste podatke tokom rada aplikacije. Pristup zajedničkom skladištu zaštićen je mehanizmom zaključavanja radi očuvanja konzistentnosti podataka pri konkurentnim operacijama.

### Ograničenja implementacije

Trenutna implementacija koristi isključivo memorijsko skladištenje. Podaci o kreiranim predmetima dostupni su tokom rada aplikacije, ali se gube nakon njenog ponovnog pokretanja. Trajno čuvanje podataka u bazi biće implementirano nakon uspostavljanja baze podataka na nivou projekta.

### Testiranje

Dodati su automatski testovi koji proveravaju:

- Uspešno kreiranje predmeta sa ispravnim podacima.
- Odbijanje kreiranja predmeta sa već postojećom oznakom.
- Odbijanje neispravne oznake ili praznog naziva.
- Normalizaciju oznake predmeta.
- Uspešno čuvanje predmeta u memorijskom skladištu.
- Odbijanje dupliranih oznaka i identifikatora.
- Deljenje podataka između različitih instanci repozitorijuma koje koriste isto skladište.
- Ispravno ponašanje pri otkazivanju operacija.

### Izmena predmeta (ST-003)

Administrator može da izmeni podatke postojećeg predmeta preko endpointa `PUT /courses/{id}`.

Izmena obuhvata naziv, opis i oznaku predmeta. Promena oznake dozvoljena je samo kada ne postoji aktivno izvođenje predmeta, dok izmena naziva i opisa ostaje dozvoljena.

Obrada zahteva realizovana je kroz `UpdateCourseHandler` u Application sloju, dok `InMemoryCourseManagementRepository` u Infrastructure sloju koristi postojeće zajedničko memorijsko skladište `InMemoryCourseStore`.

Za pristup funkcionalnosti proveravaju se administratorska ovlašćenja.

**Obrada grešaka**

Za izmenu predmeta uveden je zaseban `CourseUpdateErrorResults` mapper, koji se koristi isključivo za PUT operaciju. Postojeći GET endpointi za pretragu i prikaz predmeta nastavljaju da koriste `CourseErrorResults`, čime je sačuvano postojeće mapiranje grešaka.

Mapiranje grešaka prilikom izmene predmeta:
- `CourseNotFound` – 404 Not Found
- `DuplicateCourseCode` – 409 Conflict
- `CourseCodeLocked` – 409 Conflict
- `InvalidCourseData` – 400 Bad Request
- `CoursesUnavailable` – 500 Internal Server Error
- `RequestCancelled` – 499 (postojeća projektna konvencija)

**Čuvanje podataka**

Podaci se trenutno čuvaju u memoriji korišćenjem zajedničkog skladišta `InMemoryCourseStore`. Ovo predstavlja privremeno rešenje, jer baza podataka na nivou projekta još uvek nije uspostavljena. Prelazak na trajno čuvanje podataka biće implementiran nakon uspostavljanja baze podataka.

**Testiranje**

Dodati su aplikacioni, infrastrukturni i API testovi:
- `tests/Tests/Application/UpdateCourseHandlerTests.cs`
- `tests/Tests/Infrastructure/InMemoryCourseManagementRepositoryTests.cs`
- `tests/Tests/Api/CourseErrorResultsMappingTests.cs`

API testovi proveravaju ispravnost mapiranja grešaka postojećih GET operacija i nove PUT operacije na odgovarajuće HTTP status kodove.

### Pokretanje i početni podaci (ST-007 i ST-008, tim 2)

Podaci za ST-007 i ST-008 čuvaju se trajno u JSON fajlovima u `src/Api/App_Data`. Pri prvom pokretanju Api-ja fajlovi se sami prave i pune početnim podacima.

Iz korena repozitorijuma:

```powershell
dotnet build Solution.sln
dotnet test Solution.sln
node --test "tests/Web/*.test.mjs"
powershell -ExecutionPolicy Bypass -File scripts/seed.ps1
```

Seed skripta briše postojeće podatke i pokreće Api, koji ih ponovo upisuje. U Development okruženju Api ispisuje demo tokene studenta, nastavnika i asistenta, a na adresi koju ispiše otvara se početna strana, gde se unosi token.

### Izvođenja studenta (ST-007, US-7.1 tim 2)

Prijavljeni student dobija listu izvođenja na koja je aktivno upisan (naziv predmeta i akademska godina) preko zaštićenog `GET /api/student/izvodjenja`. ID studenta se uzima isključivo iz sesije (US-7.5), nikad iz zahtjeva. Prekinuto članstvo se ne briše, već dobija status `Terminated` i ne prikazuje se, pa istorija ostaje sačuvana. Isto izvođenje se vraća samo jednom, sortirano po akademskoj godini pa po nazivu. Predmeti, izvođenja i članstva čuvaju se trajno u JSON fajlu `src/Api/App_Data/st-007/izvodjenja.json`; ako fajla nema, pri pokretanju Api-ja pravi se sa početnim podacima, a fajl se čita pri svakom zahtevu, pa nema keša. Arhivirana izvođenja se ne prikazuju: stanje i arhiviranost daje ST-004 preko `IOfferingStatusReader` (`NonArchivedStudentOfferingsReader`), a izvođenje koje ST-004 ne poznaje i završeno, ali nearhivirano izvođenje ostaju vidljivi. Očekivani neuspjeh se ne prijavljuje izuzetkom ni `null` vrijednošću: slučaj upotrebe vraća `Result` sa kodom (`StudentRequired` → 401, `RequestCancelled` → 499). Kod: `src/Domain/Offerings`, `src/Domain/Enrollments`, `src/Domain/Common`, `src/Application/Enrollments`, `src/Infrastructure/Enrollments`. Testovi: `tests/Tests/Domain/Enrollments`, `tests/Tests/Domain/Common`, `tests/Tests/Application/Enrollments`, `tests/Tests/Infrastructure/Enrollments`, `tests/Tests/Architecture/StudentOfferingsConventionsTests.cs`.
Detalji: [docs/2/us-7.1-izvodjenja-studenta.md](docs/2/us-7.1-izvodjenja-studenta.md).

### Angažovanja nastavnog osoblja (ST-007, US-7.2 tim 2)

Prijavljeni korisnik dobija dve liste preko zaštićenog `GET /api/moja-izvodjenja`: „Predajem” (izvođenja na kojima je aktivno angažovan, sa ulogom) i „Upisan sam” (izvođenja iz US-7.1). ID korisnika se uzima isključivo iz sesije (US-7.5). Ako korisnik ima više uloga na istom izvođenju, prikazuje se najviša (odgovorni nastavnik, pa nastavnik, pa asistent), a izvođenje na kom predaje ne ponavlja se u „Upisan sam”. Uklonjen saradnik se ne briše: domenski servis `TeachingAssignmentService` zapisuje ko ga je i kada uklonio, i to izvođenje mu se više ne vraća. Očekivani neuspeh se ne prijavljuje izuzetkom ni `null` vrednošću: slučaj upotrebe vraća `Result` sa kodom (`UserRequired` → 401, `RequestCancelled` → 499), a US-7.4 i US-7.10 zavise od interfejsa `IMyOfferingsQuery`. Predmeti, izvođenja i angažovanja čuvaju se trajno u JSON fajlu `src/Api/App_Data/st-007/angazovanja.json`; ako fajla nema, pri pokretanju Api-ja pravi se sa početnim podacima. Uklonjeno angažovanje ostaje u fajlu (`removed_by`, `removed_at`), ali se ne prikazuje. Kod: `src/Domain/Staff`, `src/Application/Engagements`, `src/Infrastructure/Engagements`. Testovi: `tests/Tests/Domain/Staff`, `tests/Tests/Application/Engagements`, `tests/Tests/Infrastructure/Engagements`, `tests/Tests/Architecture/MyOfferingsConventionsTests.cs`. Detalji i dijagram toka: [docs/2/us-7.2-7.8-angazovanja-i-uloge.md](docs/2/us-7.2-7.8-angazovanja-i-uloge.md).

### Početna strana sa karticama predmeta (ST-007, US-7.7 tim 2)

`GET /` otvara početnu stranu (`src/Api/wwwroot`). Student posle unosa tokena sesije vidi kartice svojih predmeta (naziv i akademska godina) iz zaštićenog `GET /pocetna`. U Development okruženju API pri pokretanju ispisuje demo token studenta. Detalji, dijagram toka i testovi: [docs/2/us-7.7-kartice-izvodjenja.md](docs/2/us-7.7-kartice-izvodjenja.md), odluka: [ADR-0004](docs/adr/0004-web-prikaz-pocetne-strane.md).

### Prikaz izvođenja za nastavno osoblje (ST-007, US-7.8 tim 2)

Početna strana je podeljena na sekcije „Predajem” i „Upisan sam”; sekcija bez izvođenja se ne prikazuje. Na kartici u sekciji „Predajem” piše uloga korisnika („Odgovorni nastavnik”, „Nastavnik”, „Asistent”), a studentske kartice nemaju oznaku. Nepoznata uloga daje prazan tekst, a neispravan odgovor servera prazne sekcije, bez izuzetka. U Development okruženju API ispisuje i demo token nastavnika i asistentkinje. Kod: `src/Application/Home/RoleLabels.cs`, `src/Api/wwwroot/js/home-sections.js`, oznaka u `offering-card.js`, demo sesije u `src/Infrastructure/Demo/DemoSession.cs`. Testovi: `tests/Tests/Application/Home/StaffRoleLabelTests.cs`, `tests/Tests/Infrastructure/Demo/DemoStaffSessionTests.cs`, `tests/Web/home-sections.test.mjs`, `tests/Web/offering-card-role.test.mjs`.

### Otvorene aktivnosti i bedž (ST-007, US-7.3 i US-7.9 tim 2)

Za svako izvođenje na koje je student upisan sistem broji otvorene aktivnosti (objavljene, podržane u registru US-7.6, sa rokom u budućnosti i bez važeće predaje) i prikazuje ih kao bedž na kartici; kada je broj 0, bedža nema. Pojedinačni produžen rok studenta važi umesto zajedničkog; pravilo je spremno, a rokovi za zadatke iz ST-011 počinju da važe kada ST-015 uđe u `main`. Pravilo postoji na jednom mestu (`OpenActivityRule`), aktivnosti, predaje i pojedinačni rokovi čuvaju se trajno u JSON fajlu `src/Api/App_Data/st-007/aktivnosti.json` (pravi se pri prvom pokretanju), broj se ne kešira, a očekivani neuspeh se vraća kao `Result` sa kodom, bez izuzetaka i `null` vrednosti. Kod: `src/Domain/Activities`, `src/Application/Activities`, `src/Infrastructure/Activities`, bedž u `src/Api/wwwroot/js/offering-card.js`. Detalji, dijagram toka i testovi: [docs/2/us-7.3-7.9-otvorene-aktivnosti.md](docs/2/us-7.3-7.9-otvorene-aktivnosti.md).

### Registar podržanih funkcija (ST-007, US-7.6 tim 2)

Sistem vodi listu podržanih vrsta aktivnosti (obaveštenje, materijal, zadatak) i funkcionalnih oblasti, kako početni pregled ne bi prikazivao veze ka funkcijama koje ne rade. Lista je u `src/Infrastructure/Dashboard/SupportedFeatures.cs`, a pravila u `src/Domain/Dashboard/FeatureRegistry.cs`. Nepodržana vrsta aktivnosti se ne broji u otvorenim aktivnostima (US-7.3) i nema vezu na početnoj strani (US-7.4, US-7.10). `GET /features` vraća podržane vrste i oblasti, a `GET /features/activity-types/{vrsta}` proverava da li je vrsta podržana; isti spisak ispisuje i konzolna aplikacija (`dotnet run --project src/ConsoleUi -- st-007`). Testovi: `tests/Tests/Domain/Dashboard`, `tests/Tests/Application/Dashboard`, `tests/Tests/Infrastructure/Dashboard`.

### Servis početnog pregleda (ST-007, US-7.4 tim 2)

Jedan servis, `GetHomeOverviewHandler`, sastavlja ceo početni pregled iz izvornih evidencija: izvođenja iz US-7.1 i US-7.2, broj otvorenih aktivnosti iz US-7.3 i veze prema registru podržanih funkcija (US-7.6). Servis nema keš ni sopstvene kopije članstva, rokova i stanja, pa svaki zahtev ponovo čita izvore. Zaštićeni `GET /pocetna` vraća JSON sa listama `teaching` („Predajem”) i `enrolled` („Upisan sam”); bez važeće sesije vraća 401. Kod: `src/Application/Home`, endpoint u `src/Api/Home/HomeEndpoints.cs`. Testovi: `tests/Tests/Application/Home/GetHomeOverviewHandlerTests.cs` (spajanje US-7.1–7.3, isto izvođenje samo jednom, drugi poziv ponovo čita izvor, prazan pregled, prazan ID).

### Identitet iz sesije (ST-007, US-7.5 tim 2)

Početni pregled vidi samo prijavljen, aktivan nalog. Iz zahteva se čita isključivo token iz zaglavlja `Authorization: Bearer …`; ID korisnika daje sesija, nikad query, ruta ili telo zahteva. Bez važeće sesije ili sa deaktiviranim nalogom svi endpointi početnog pregleda vraćaju 401, i to već pri sledećem zahtevu, jer se stanje naloga proverava pri svakom zahtevu. Očekivani neuspeh se ne prijavljuje izuzetkom ni `null` vrednošću: `ResolveSessionUserHandler` vraća `Result` sa kodom (`TokenRequired`, `SessionNotFound`, `AccountInactive`). Sesije (samo SHA-256 heš tokena, nikad sam token) i stanje naloga čuvaju se trajno u JSON fajlu `App_Data/st-007/identitet.json`, pa važe i posle ponovnog pokretanja; za korisnika iz ST-001 važi njegovo stanje naloga (aktiviran i aktivan). Kod: `src/Application/Identity`, `src/Infrastructure/Identity`, `src/Api/Identity`. Testovi: `tests/Tests/Application/Identity`, `tests/Tests/Infrastructure/Identity`, `tests/Tests/Api/SessionIdentityEndpointTests.cs` (deaktiviran nalog dobija 401 pri sledećem zahtevu) i `tests/Tests/Architecture/SessionIdentityConventionsTests.cs`.

### Veze ka sadržaju i obavezama (ST-007, US-7.10 tim 2)

Kartica na početnoj strani ima vezu ka stranici izvođenja, ka podržanim delovima predmeta i ka svakom otvorenom zadatku (`openTasks` u `GET /pocetna`). Šta je otvoreno odlučuje isto pravilo kao bedž (US-7.3, US-7.9), a vezu pravi registar (US-7.6), pa nacrt i nepodržane funkcije nemaju vezu. Ovlašćenje se proverava i pri otvaranju veze, ne samo pri prikazu: `GET /offerings/{id}`, `/offerings/{id}/{deo}` i `/offerings/{id}/assignments/{zadatakId}` vraćaju 404 za tuđ predmet i za nacrt koji otvara student, a 401 bez sesije. Kod: `src/Application/Home` (`OpenTaskLinkReader`, `CheckContentAccessHandler`), `src/Api/Home/HomeEndpoints.cs` i `src/Api/wwwroot/js/offering-links.js`. Testovi: `tests/Tests/Application/Home` (`OpenTaskLinkReaderTests`, `HomeOverviewOpenTaskLinksTests`, `CheckContentAccessHandlerTests`), `tests/Tests/Api/ContentLinkEndpointTests.cs` i `tests/Web/offering-links.test.mjs`. Ručna provera: u Development okruženju ERS ima jedan objavljen zadatak i jedan nacrt; demo student vidi vezu samo ka objavljenom, a klik na vezu ispisuje šta je otvoreno.

### Učitavanje, prazno stanje i greška (ST-007, US-7.11 tim 2)

Početna strana jasno razlikuje tri stanja: dok odgovor stiže prikazuje „Učitavanje predmeta…”, korisnik bez izvođenja dobija poruku da nema nijedan predmet, a kada server nije dostupan prikazuje se greška sa dugmetom „Pokušaj ponovo”. Istekla sesija (401) briše token i traži novu prijavu. Vreme poslednjeg učitavanja prikazuje se u formatu dd.MM.yyyy. HH:mm u lokalnoj zoni pregledača. Kod ne baca izuzetke i ne vraća `null`: nepoznato stanje vraća `false`, a neispravan datum prazan tekst. `GET /pocetna` šalje `Cache-Control: no-store`, pa se ne prikazuju stari podaci. Kod: `src/Api/wwwroot/js/home-status.js`, `home-page.js` i `date-format.js`. Testovi: `tests/Web/home-status.test.mjs`, `home-page.test.mjs` (test za svako od tri stanja), `date-format.test.mjs` i `tests/Tests/Api/HomeStatesPageTests.cs`. Pokretanje JS testova:

    node --test "tests/Web/*.test.mjs"

Ručna provera: u alatima pregledača (F12 → Network) uključiti **Offline** posle učitavanja i ponovo uneti token; pojavljuje se greška sa dugmetom, a posle vraćanja na **No throttling** dugme ponovo učitava kartice.

### Testovi prihvatanja početnog pregleda (ST-007, US-7.12 tim 2)

Automatski testovi prihvatanja (`tests/Tests/Acceptance`) proveravaju ceo početni pregled nad pravim komponentama US-7.1–7.10 i kroz zaštićeni `GET /pocetna`: student iz dva predmeta sa jednim otvorenim zadatkom vidi oba predmeta i vezu ka zadatku, promena roka se vidi već pri sledećem zahtevu, odgovor se ne kešira i meri se vreme odgovora za korisnika sa 10 izvođenja. Podaci u testovima su sintetički. Pokretanje samo testova prihvatanja:

    dotnet test Solution.sln --filter "TestCategory=Acceptance" --logger "console;verbosity=detailed"

Rezultati izvršavanja i merenja: [docs/2/us-7.12-testovi-prihvatanja.md](docs/2/us-7.12-testovi-prihvatanja.md).


### Model obaveštenja i trajno čuvanje (ST-008, US-8.1 tim 2)

Obaveštenje na predmetu (`Announcement`) ima naslov, tekst, autora, izvođenje, stanje i vremena `created_at`, `published_at` i `updated_at`. Stanje je samo Nacrt, Objavljeno ili Povučeno, nacrt nema vreme objave, a nijedno vreme nije pre nastanka. Obaveštenja se čuvaju trajno u JSON fajlu `src/Api/App_Data/st-008/obavestenja.json` (putanja u `appsettings.json`, folder je u `.gitignore`). Pri pokretanju Api-ja, ako fajla nema, migracija pravi fajl verzije 1 sa početnim testnim podacima za ERS 2026/27. Ostale priče ST-008 koriste samo port `IAnnouncementRepository`: upis i izmena vraćaju `Result`, a nepostojeće obaveštenje je prazan objekat (`Id == Guid.Empty`), bez izuzetaka i `null` vrednosti. Kod: `src/Domain/Announcements`, `src/Application/Announcements`, `src/Infrastructure/Announcements`, `src/Infrastructure/Demo/AnnouncementDemoData.cs`. Testovi: `tests/Tests/Domain/Announcements`, `tests/Tests/Infrastructure/Announcements`, `tests/Tests/Architecture/StudentOfferingsConventionsTests.cs`. Detalji: [docs/2/us-8.1-model-obavestenja.md](docs/2/us-8.1-model-obavestenja.md), odluka: [ADR-0008](docs/adr/0008-st-008-obavestenja-json.md).

### Čuvanje nacrta obaveštenja (ST-008, US-8.2 tim 2)

Nastavno osoblje angažovano na izvođenju čuva nacrt obaveštenja sa naslovom i tekstom preko `POST /api/izvodjenja/{offeringId}/obavestenja`. Naslov i tekst ne smeju biti prazni ni samo razmaci (pravilo modela iz US-8.1), autor je korisnik iz sesije, a vreme nastanka daje `TimeProvider`. Nacrt dobija stanje Nacrt i čuva se u JSON fajlu obaveštenja (US-8.1). Odgovor je 201 sa nacrtom; student ili osoblje drugog predmeta dobijaju 403 `AnnouncementAccessDenied`, a prazan naslov ili tekst 400, bez izuzetaka i `null` vrednosti. Kod: `src/Application/Announcements/CreateAnnouncementDraftHandler.cs`, `ICreateAnnouncementDraft.cs`, `AnnouncementDraftDto.cs`, `src/Api/Announcements/CreateAnnouncementDraftEndpoint.cs`. Testovi: `tests/Tests/Application/Announcements/CreateAnnouncementDraftHandlerTests.cs`, `tests/Tests/Architecture/AnnouncementDraftConventionsTests.cs`. Detalji: [docs/2/us-8.2-cuvanje-nacrta.md](docs/2/us-8.2-cuvanje-nacrta.md).

### Ovlašćenja osoblja po izvođenju (ST-008, US-8.4 tim 2)

Obaveštenja piše i menja samo osoblje aktivno angažovano na tom izvođenju (angažovanja iz US-7.2). Nastavnik i odgovorni nastavnik mogu i da objave, a asistent samo ako ima pravo objave iz ST-030 na tom izvođenju. Saradnik uklonjen sa izvođenja, osoblje drugog predmeta i student dobijaju 403 samo sa kodom `AnnouncementAccessDenied`, bez sadržaja obaveštenja. Ostale priče ST-008 pozivaju zajednički port `IAnnouncementAccess` (`CanWriteAsync`, `CanPublishAsync`), bez izuzetaka i `null` vrednosti. Kod: `src/Application/Announcements/StaffAnnouncementAccess.cs`, `src/Infrastructure/Announcements/JsonPublishRightStore.cs` (prava objave trajno u `App_Data/st-008/prava-objave.json`). Testovi: `tests/Tests/Application/Announcements/StaffAnnouncementAccessTests.cs`, `tests/Tests/Infrastructure/Announcements/JsonPublishRightStoreTests.cs`. Detalji: [docs/2/us-8.4-ovlascenja-osoblja.md](docs/2/us-8.4-ovlascenja-osoblja.md).

### Objava i povlačenje obaveštenja (ST-008, US-8.3 tim 2)

Osoblje sa pravom objave (US-8.4) objavljuje nacrt i povlači objavljeno obaveštenje. Dozvoljeni prelazi su samo Nacrt → Objavljeno, uz zapis vremena objave, i Objavljeno → Povučeno, bez brisanja zapisa. Ponovljena objava već objavljenog obaveštenja ništa ne menja, pa ne nastaje duplikat. Ostali prelazi se odbijaju sa 409 i jasnom porukom (kodovi `OnlyDraftCanBePublished`, `OnlyPublishedCanBeWithdrawn`), bez izuzetaka i `null` vrednosti. Pravilo prelaza je na jednom mestu, u domenskom servisu `AnnouncementPublication`. Rute: `POST /api/obavestenja/{id}/objava` i `POST /api/obavestenja/{id}/povlacenje`. Kod: `src/Domain/Announcements/AnnouncementPublication.cs`, `src/Application/Announcements/PublishAnnouncementHandler.cs`, `WithdrawAnnouncementHandler.cs`, `src/Api/Announcements/AnnouncementPublicationEndpoints.cs`. Testovi: `tests/Tests/Domain/Announcements/AnnouncementPublicationTests.cs`, `tests/Tests/Application/Announcements/PublishAnnouncementHandlerTests.cs`, `WithdrawAnnouncementHandlerTests.cs`. Detalji: [docs/2/us-8.3-objava-i-povlacenje.md](docs/2/us-8.3-objava-i-povlacenje.md).

### Izmena obaveštenja i evidencija vremena (ST-008, US-8.5 tim 2)

Angažovano osoblje (US-8.4) preko `PUT /api/obavestenja/{id}` menja naslov i tekst nacrta ili objavljenog obaveštenja, uz istu validaciju kao pri čuvanju nacrta (`Announcement.Validate()`: naslov i tekst nisu prazni ni samo razmaci). Vreme poslednje izmene se ažurira, a autor, vreme nastanka, stanje i vreme objave ostaju nepromenjeni. Povučeno obaveštenje se ne menja (400 `AnnouncementWithdrawn`), nepostojeće daje 404, a korisnik bez angažovanja 403 `AnnouncementAccessDenied`. Uspešna izmena vraća 204, bez izuzetaka i `null` vrednosti. Kod: `src/Application/Announcements/EditAnnouncementHandler.cs`, `EditAnnouncementErrorCodes.cs`, `src/Api/Announcements/EditAnnouncementEndpoint.cs`, `EditAnnouncementRequest.cs`. Test: `tests/Tests/Application/Announcements/EditAnnouncementHandlerTests.cs` (izmena menja `updated_at`, a ne `created_at`). Detalji: [docs/2/us-8.5-izmena-obavestenja.md](docs/2/us-8.5-izmena-obavestenja.md).

### Lista obaveštenja za studenta (ST-008, US-8.6 tim 2)

Student preko `GET /api/obavestenja` dobija samo objavljena obaveštenja izvođenja na kojima ima aktivno članstvo (US-7.1), poređana po vremenu objave, najnovija prvo. Nacrt i povučeno obaveštenje se ne vraćaju, arhivirana izvođenja (ST-004) se ne vide, a student bez aktivnog članstva dobija praznu listu. Student se uzima iz sesije, bez izuzetaka i `null` vrednosti. Kod: `src/Application/Announcements/ListStudentAnnouncementsHandler.cs`, `StudentAnnouncementDto.cs`, `src/Api/Announcements/StudentAnnouncementsEndpoint.cs`. Test: `tests/Tests/Application/Announcements/ListStudentAnnouncementsHandlerTests.cs`. Detalji: [docs/2/us-8.6-lista-za-studenta.md](docs/2/us-8.6-lista-za-studenta.md).

### Lista obaveštenja za osoblje (ST-008, US-8.8 tim 2)

Osoblje angažovano na izvođenju preko `GET /api/izvodjenja/{offeringId}/obavestenja` vidi sva obaveštenja tog izvođenja u svim stanjima, uključujući nacrte i povučena. Svako obaveštenje ima oznaku stanja (Nacrt, Objavljeno, Povučeno), autora (`authorId`, `isOwn`) i vreme poslednje izmene (`updatedAt`), a lista je poređana po poslednjoj izmeni. Filter `?stanje=nacrt|objavljeno|povuceno` vraća samo jedno stanje; nepoznat filter daje 400, a student ili osoblje drugog predmeta dobijaju 403 `AnnouncementAccessDenied`. Podaci se čitaju iz JSON tabele obaveštenja (US-8.1), bez izuzetaka i `null` vrednosti. Kod: `src/Application/Announcements/ListStaffAnnouncementsHandler.cs`, `IListStaffAnnouncements.cs`, `StaffAnnouncementDto.cs`, `AnnouncementStateLabels.cs`, `src/Api/Announcements/StaffAnnouncementsEndpoint.cs`. Testovi: `tests/Tests/Application/Announcements/ListStaffAnnouncementsHandlerTests.cs`, `AnnouncementStateLabelsTests.cs`, `tests/Tests/Architecture/StaffAnnouncementsConventionsTests.cs`. Detalji: [docs/2/us-8.8-lista-za-osoblje.md](docs/2/us-8.8-lista-za-osoblje.md).

### Forma za pisanje obaveštenja (ST-008, US-8.7 tim 2)

Nastavno osoblje otvara formu vezom „Novo obaveštenje” na kartici u sekciji „Predajem” (stranica `obavestenje.html?izvodjenje=<id>`). U formi piše naslov i tekst, čuva nacrt (Sačuvaj nacrt) i objavljuje ga (Objavi), preko postojećih ruta US-8.2, US-8.5 i US-8.3. Prazan naslov ili tekst daje grešku ispod tog polja, i kad je proveri forma i kad je vrati server. Objavljeno obaveštenje se povlači tek posle potvrde koja je deo stranice, ne prozor pregledača. Forma koristi isti token sesije kao početna strana (`session-token.js`) i ne baca izuzetke. Statički fajlovi se šalju sa `Cache-Control: no-cache`, pa se izmena JS-a i CSS-a vidi bez brisanja keša. Kod: `src/Api/wwwroot/obavestenje.html`, `src/Api/wwwroot/js/announcement-form.js`, `announcement-api.js`, `obavestenje.js`, veza u `offering-card.js`. Testovi: `tests/Web/announcement-form.test.mjs`, `announcement-api.test.mjs`, `offering-card.test.mjs`, `tests/Tests/Api/AnnouncementFormPageTests.cs`. Detalji: [docs/2/us-8.7-forma-za-pisanje.md](docs/2/us-8.7-forma-za-pisanje.md).

### Prikaz obaveštenja studentu (ST-008, US-8.9 tim 2)

Student na kartici u sekciji „Upisan sam” otvara vezu „Obaveštenja predmeta” (stranica `obavestenja.html?izvodjenje=<id>`) i čita objavljena obaveštenja tog izvođenja: naslov, tekst, autora i datum u formatu dd.MM.yyyy. HH:mm. Lista dolazi sa `GET /api/obavestenja` (US-8.6), uz token samo u zaglavlju; odgovor sada nosi i ime autora (`authorName`, „Nastavno osoblje” kada autor nije poznat). Prazna lista i neuspelo učitavanje prikazuju različite poruke, a prikaz je prilagođen uskom ekranu. Bez izuzetaka i `null` vrednosti. Kod: `src/Api/wwwroot/js/student-announcements.js`, `obavestenja.js`, `obavestenja.html`, `src/Application/Announcements/IAnnouncementAuthorNames.cs`, `src/Infrastructure/Announcements/UserAnnouncementAuthorNames.cs`. Testovi: `tests/Web/student-announcements.test.mjs`, `StudentAnnouncementAuthorTests`, `UserAnnouncementAuthorNamesTests`. Detalji: [docs/2/us-8.9-prikaz-za-studenta.md](docs/2/us-8.9-prikaz-za-studenta.md).

### Sistemsko obaveštenje pri objavi (ST-008, US-8.10 tim 2)

Kada osoblje objavi obaveštenje, svaki student sa aktivnim upisom na tom izvođenju dobija tačno jedno sistemsko obaveštenje (ST-017) sa vezom na obaveštenje. Nacrt i povlačenje ne šalju ništa, a ponovljena objava ne pravi duplikat, jer je ključ događaja isti. Neobjavljeno obaveštenje se odbija kodom `AnnouncementNotPublished`, bez izuzetaka i `null` vrednosti. Kod: `src/Application/Announcements/AnnouncementPublishedNotifier.cs`, poziv posle uspešne objave u `src/Api/Announcements/AnnouncementPublicationEndpoints.cs`. Test: `tests/Tests/Application/Announcements/AnnouncementPublishedNotifierTests.cs`. Detalji: [docs/2/us-8.10-sistemsko-obavestenje.md](docs/2/us-8.10-sistemsko-obavestenje.md).

### Zaštita pristupa preko identifikatora (ST-008, US-8.11 tim 2)

`GET /api/obavestenja/{id}` pri svakom zahtevu iznova proverava stanje obaveštenja, aktivno članstvo studenta (US-7.1) i angažovanje osoblja (US-8.4): student vidi samo objavljeno obaveštenje svog izvođenja, osoblje i nacrt, a povučeno niko. Nepostojeće i nedostupno obaveštenje daju isti odgovor (404 `AnnouncementNotFound`), pa se promenom ID-a u URL-u ne može saznati da nacrt postoji. Pretraga (ST-018) sada dobija i stvarna obaveštenja (`AnnouncementSearchSource`) i filtrira ih istim pravilom, pa student ne vidi nacrt ni u pogocima ni u broju pogodaka. Bez izuzetaka i `null` vrednosti. Kod: `src/Application/Announcements/GetAnnouncementHandler.cs`, `src/Api/Announcements/AnnouncementDetailsEndpoint.cs`, `src/Infrastructure/Search/AnnouncementSearchSource.cs`. Testovi: `tests/Tests/Application/Announcements/GetAnnouncementHandlerTests.cs` (promena ID-a ne otkriva nacrt), `tests/Tests/Infrastructure/AnnouncementSearchSourceTests.cs`. Detalji: [docs/2/us-8.11-zastita-pristupa.md](docs/2/us-8.11-zastita-pristupa.md).

### Testovi prihvatanja ST-008 (ST-008, US-8.12 tim 2)

Tri testa prihvatanja proveravaju ceo tok obaveštenja nad pravim komponentama US-8.1–US-8.6: nacrt → objava → izmena → povlačenje sa proverom vremena posle svakog koraka, student vidi objavljena obaveštenja svog izvođenja od najnovijeg, a student drugog izvođenja ih ne vidi. Podaci su sintetički, u privremenim JSON fajlovima. Test: `tests/Tests/Acceptance/St008AcceptanceTests.cs`. Pokretanje: `dotnet test tests/Tests/Tests.csproj --filter "FullyQualifiedName~St008AcceptanceTests"`. Rezultati: [docs/2/us-8.12-testovi-prihvatanja.md](docs/2/us-8.12-testovi-prihvatanja.md).

## ST-001: Korisnički nalozi

**Dodeljivanje uloga i skladištenje korisničkih podataka (sprint 1).** Korisnik (`User`) ima jednu od uloga `Administrator`, `Nastavnik`, `Asistent` ili `Student` (`UserRole`), a uloga se zadaje pri kreiranju kroz `CreateUserCommand`. Podaci se validiraju u domenu, a korisničko ime se normalizuje (trim i mala slova). Čuvanje ide kroz port `IUserRepository`, a memorijska implementacija `InMemoryUserRepository` pod `lock`-om garantuje jedinstvenost ID-a i korisničkog imena. Radnje koje sme samo administrator proverava `AdministratorGuard`.

**Aktivacija naloga (sprint 2).** Nalog se aktivira jedinstvenim kodom: administrator izdaje kod, korisnik njime aktivira nalog.

- Kod je nasumičan (32 bajta), važi 24 sata i može se iskoristiti samo jednom.
- Novi kod za istog korisnika poništava prethodni.
- Izdavanje koda je dozvoljeno samo administratoru, a aktivacija je javna jer je sam kod dokaz.

| Ruta | Ko sme | Odgovori |
| --- | --- | --- |
| `POST /users/{userId}/activation-code` | administrator | 201, 401, 403, 404, 409 |
| `POST /users/activate` | svako ko ima kod | 200, 400, 404, 409 |

**Gde je kod:** `Domain/Users` (`User`, `UserRole`, `ActivationCode`), `Application/Users` (`IUserRepository`, `AdministratorGuard`, `IssueActivationCodeHandler`, `ActivateWithCodeHandler`), `Infrastructure/Users` (`InMemoryUserRepository`, `InMemoryActivationCodeRepository`, `DemoUsers`), `Api/Users` (`ActivationEndpoints`).

**Testovi:** `dotnet test Solution.sln` pokreće testove za `User`, `InMemoryUserRepository` (uključujući paralelno dodavanje), `AdministratorGuard` i aktivaciju (važeći, istekao i iskorišćen kod, zamena koda, ovlašćenja).

**Ograničenja:**
- Aktivacioni kodovi se čuvaju u memoriji i nestaju kad se aplikacija ugasi. Nalozi se pri `dotnet run` čuvaju trajno (videti ST-002).
- Kod se vraća administratoru u odgovoru, jer slanje mejlom nije deo ovog zadatka.
- Identitet aktera dolazi iz demo prijave (`X-Demo-UserId`, samo u Development okruženju), što nije prava autentifikacija.
- HTTP testovi za rute aktivacije nisu dodati.

### Deaktivacija naloga

Aktivan administrator može da deaktivira postojeći korisnički nalog preko zaštićenog endpointa `PUT /users/{userId}/deactivate`. Identitet administratora preuzima se iz prijavljene sesije (`Authorization: Bearer ...`), a ne iz tela zahteva.

Pre deaktivacije proverava se da li akter postoji i ima administratorsku ulogu, kao i da li ciljni korisnik postoji i već nije deaktiviran. Deaktivacija poslednjeg aktivnog administratora nije dozvoljena. Provera broja aktivnih administratora i promena statusa izvršavaju se u okviru iste zaključane operacije u `InMemoryUserRepository`, čime se sprečava da konkurentni zahtevi deaktiviraju sve administratore.

**HTTP odgovori**

| Ishod | HTTP status |
| --- | --- |
| Uspešna deaktivacija | 204 No Content |
| Nevažeća sesija ili neaktivan nalog aktera | 401 Unauthorized |
| Akter nema administratorsku ulogu | 403 Forbidden |
| Ciljni korisnik ne postoji | 404 Not Found |
| Neispravan identifikator (`Guid.Empty`) | 400 Bad Request |
| Ciljni nalog je već deaktiviran | 409 Conflict |
| Pokušaj deaktivacije poslednjeg aktivnog administratora | 409 Conflict |
| Otkazan zahtev | 499 |

Odgovori sa greškom sadrže `code` i `message`. Nakon deaktivacije, pristup deaktiviranog korisnika zaštićenim endpointima odbija se već pri sledećem zahtevu, jer se i aktivacija kodom (`IsActivated`) i status naloga (`IsActive`) proveravaju kroz `IUserRepository` i `InMemoryAccountStatusReader`.

**Gde je kod:** `src/Domain/Users` (`User.Status.cs`, `UserErrors.cs`), `src/Application/Users` (`IUserRepository.cs`, `AdministratorGuard.cs`, `DeactivateUserHandler.cs`), `src/Infrastructure/Users` (`InMemoryUserRepository.cs`), `src/Infrastructure/Identity` (`InMemoryAccountStatusReader.cs`) i `src/Api/Users` (`UserEndpoint.cs`).

**Testiranje:** Dodati su domenski, aplikacioni, infrastrukturni i API testovi koji proveravaju uspešnu deaktivaciju, neovlašćene pokušaje, nepostojeće i već deaktivirane korisnike, zaštitu poslednjeg aktivnog administratora, konkurentne zahteve i odbijanje pristupa nakon deaktivacije. Testovi se pokreću komandom `dotnet test Solution.sln --configuration Release`.

**Ograničenje:** Korisnički nalozi i njihovi statusi trenutno se čuvaju u memoriji. Deaktivacija nije trajno sačuvana nakon ponovnog pokretanja aplikacije.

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

Pokretanje i provera ST-031 i ST-032 kroz HTTP API (demo tokeni, skripta sa 12 koraka za Windows, macOS i Linux): [docs/st-031-032/pokretanje.md](docs/st-031-032/pokretanje.md).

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

Očekivani ispis polaznog demoa: naslov "STUDIUM | Demonstracija čitanja kataloga"
i spisak predmeta (ERS, OIB). Program se završava sa kodom 0.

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

**Automatska provera pravila tima.** `Tim5ConventionsTests` (tests/Tests/Architecture) pri svakom zahtevu za spajanje proverava da u kodu tima 5 nema `throw`, `ThrowIf`, `try` ni `catch` (greške idu kroz `Result`, ADR-0006) i da slojevi zavise samo ka unutra (Domain ni od koga, Application samo od Domain). Novi fajl u folderima tima automatski ulazi u proveru. Lokalno:

    dotnet test Solution.sln --filter "FullyQualifiedName~Tim5ConventionsTests"
    
**Pravilo „bez null" po folderima.** Test `Tim5NullFreeFolders_WhenScanned_HaveNoNullValues` proverava da u folderima tima koji su već očišćeni nema `is null` ni `is not null`, poređenja ni dodele `null`, `return null`, `null!`, `default!`, `.Value!` ni tipova koji mogu biti `null` (`T?`, npr. `Course? Find()`, `Task<T?>`, `Task<List<T>?>`). Komentari se ne proveravaju. Trenutno važi za `src/Domain/Academic`, `src/Domain/Staff` i `src/Api/Academic`; kad član tima očisti svoj folder, dodaje ga u listu `NullFreeFolders`, pa pravilo od tada važi i za njega.

### Početni podaci i seed (tim 5)

Za čist početak, iz korena repozitorijuma:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/seed.ps1   # Windows
sh scripts/seed.sh                                          # Linux / macOS
```

Zajednička seed skripta briše sačuvane podatke svakog tima (tim 5: SQLite baza `App_Data/studium.db` i njeni pomoćni fajlovi) i na kraju pokreće Api. Pri pokretanju `Tim5Database.OpenAsync` (`src/Infrastructure/Persistance`) pravi bazu i tabele, a praznu bazu puni iz `InitialAcademicData` (`src/Infrastructure/Demo`). Puna baza se ne dira, pa ponovno pokretanje ne pravi duplikate, a ponovljeni seed vraća sve na početak.

Posle seed-a za tim 5 postoje:

- akademska godina 2025/2026 (01.10.2025 – 30.09.2026);
- izvođenja ERS (Završeno, arhivirano) i OIB (Završeno), oba sa odgovornim nastavnikom Petrom Petrovićem;
- nalozi Petar Petrović (nastavnik), Ana Anić (asistent) i Marko Marković (nastavnik), upisani preko `IUserRepository` samo ako ne postoje (`InitialAcademicData.AddAccountsAsync`), pa ih imenik osoblja prepoznaje.

Povezivanje baze i naloga sa Api-jem je u `src/Api/Program.cs` (Nikola Gligić, trajno čuvanje). Ceo tok pripreme predmeta (godina 2026/2027, izvođenje, osoblje, pregled) prikazuje `--tok`, [opis](docs/tim5/st-004-tok-baza.md).

Testovi ovog dela:

    dotnet test Solution.sln --filter "FullyQualifiedName~Tim5DatabaseTests|FullyQualifiedName~InitialAcademicDataTests|FullyQualifiedName~InitialAccountsTests|FullyQualifiedName~FullFlowDemoSmokeTests"

## ST-004: akademske godine i izvođenja predmeta (tim 5)

Implementacija sa memorijskim i trajnim (SQLite) skladištem, videti *Trajno čuvanje*. Nije kompletan ST-004 (videti *Ograničenja*).

### Pokretanje ST-004 demoa

```bash
dotnet run --project src/ConsoleUi -- --demo-st004  # godina, izvođenje i odbijeni pokušaji
dotnet run --project src/ConsoleUi -- --demo-godine # akademske godine
dotnet run --project src/ConsoleUi -- --sve         # oba scenarija
dotnet run --project src/ConsoleUi -- --tok         # ceo tok sa SQLite bazom i početnim podacima (pokrenuti dvaput)
dotnet run --project src/ConsoleUi -- --demo-pretraga # pretraga izvođenja po stanju
dotnet run --project src/ConsoleUi -- st-005-zamjena # dodela i zamena odgovornog nastavnika (SQLite)
```

`--demo-godine` ispisuje korake 1–7; odbijeni unosi se prikazuju kao `ODBIJENO - ...`, a neočekivan ishod kao `[GRESKA DEMOA]`.

U Visual Studio-u: desni klik na `ConsoleUi` → *Properties* → *Debug* → *Command line arguments* (npr. `--demo-st004`).

### Veb ulaz: stanje izvođenja

`GET /offerings/statuses?ids={id1}&ids={id2}` vraća za svako postojeće izvođenje stanje (U pripremi, Aktivno, Završeno) i da li je arhivirano. Korisnik se uzima iz sesije (`Authorization: Bearer ...`), a stanje vidi samo administrator (`AdministratorGuard`).

| Odgovor | Kada |
| --- | --- |
| 200 | lista `{ offeringId, state, isArchived }`; nepostojeća izvođenja se preskaču |
| 400 | prazan spisak, neispravan identifikator ili više od 100 izvođenja |
| 401 | korisnik nije prijavljen |
| 403 | korisnik nije administrator |

Pravila su u `GetOfferingStatusesHandler` (Application), koji čita podatke preko ugovora `IOfferingStatusReader`. Testovi:

    dotnet test Solution.sln --filter "FullyQualifiedName~OfferingStatusesHandlerTests"

### Urađeno

**KT1**
- Domain: `AcademicYear`, `CourseOffering`, `OfferingState`
- Application: kreiranje, pregled, pretraga i izmena akademskih godina; kreiranje izvođenja
- Infrastructure: `InMemoryAcademicYearRepository`, `InMemoryCourseOfferingRepository` (atomarno dodavanje uz `lock`)
- Dijagrami arhitekture i toka podataka

**KT2**
- Povezivanje sa ST-002: otvaranje i izmenu akademske godine, otvaranje izvođenja, promenu stanja i arhiviranje izvođenja mogu da urade samo administratori (`UserContext`, `UserRole`, polje `RequestedBy` u komandama)
- Svi handleri vraćaju `Result` ([ADR-0006](docs/adr/0006-result-umesto-izuzetaka.md)), bez izuzetaka; odbijena operacija ne menja sačuvane podatke
- Povezivanje sa ST-003: `InMemoryCourseOfferingRepository` implementira `ICourseOfferingLookup`
- Povezivanje sa ST-006: novi interfejs `IOfferingStateReader` (postojanje i stanje izvođenja)
- ConsoleUi: ST-004 demo se bira argumentom; greške se prikazuju iz `Result`-a, bez try/catch
- Promena stanja i arhiviranje izvođenja (`ChangeOfferingStateHandler`, `ArchiveCourseOfferingHandler`), samo administrator
- Testovi: `IntegrationContractsTests`, `OfferingAuthorizationTests`, `AcademicYearsRulesTests`, `AcademicYearsAuthorizationTests`, `OfferingStateRulesTests`, `CourseOfferingArchiveTests`
- Ažurirani dijagram arhitekture i DFD

### Poslovna pravila

- Oznaka akademske godine je obavezna, bez razmaka na krajevima i jedinstvena bez obzira na velika i mala slova.
- Početak godine prethodi završetku; izmena zadržava isti Id.
- Akademsku godinu mogu da otvore i izmene samo prijavljeni administratori.
- Izvođenje je jedinstveno za par (predmet, akademska godina); deaktiviran predmet ne može dobiti novo izvođenje.
- Izvođenje može otvoriti samo prijavljen administrator.
- Stanja izvođenja idu samo unapred: U pripremi → Aktivno → Završeno; arhivira se samo završeno izvođenje, jednom.
- Odbijena operacija ne menja prethodno važeće stanje.

### Integracija sa drugim delovima

| Deo | Smer | Interfejs | Status |
| --- | --- | --- | --- |
| ST-002 prijava i uloge | ST-004 koristi | `UserContext`, `UserRole` | povezano |
| ST-003 katalog predmeta | ST-004 koristi | `ICourseReader` (postojanje i `IsActive` predmeta) | povezano |
| ST-003 katalog predmeta | ST-003 koristi ST-004 | `ICourseOfferingLookup` (ima li aktivnih izvođenja) | povezano |
| ST-006 upis studenata | ST-006 koristi ST-004 | `IOfferingStateReader` (stanje izvođenja) | povezano |
| ST-007 početni pregled | ST-007 koristi ST-004 | `IOfferingStatusReader` (stanje i arhiviranost više izvođenja) | povezano: ST-007 US-7.1 (`NonArchivedStudentOfferingsReader`) ne prikazuje arhivirana izvođenja |
| ST-005 nastavnici | ST-005 koristi ST-004 | `CourseOffering.Id` | u toku |

### Ograničenja

- Pregled izvođenja po akademskoj godini i pretraga izvođenja po stanju su urađeni (videti *Pregled akademske godine* i *Pretraga izvođenja po stanju*). Pretraga važi za sve godine zajedno, nema filtera po godini ni po predmetu.
- Podaci se čuvaju u SQLite fajlu (videti Trajno čuvanje); in-memory repozitorijumi ostaju za testove i demo scenarije. Jedinstvenost oznake godine i para (CourseId, AcademicYearId) čuva sama baza.
- Arhiviranje završenog izvođenja je urađeno; poseban zahtev za arhivu (ST-091) nije deo ST-004.

### Trajno čuvanje (ST-004 i ST-005, tim 5: domen i baza)

Godine, izvođenja i angažovanja nastavnika čuvaju se u SQLite fajlu, pa ostaju i posle ponovnog pokretanja. Kod: `src/Infrastructure/Persistance` (`SqliteStore`, `SqliteAcademicYearRepository`, `SqliteCourseOfferingRepository`, `SqliteTeachingAssignmentRepository`). Isti interfejsi kao in-memory repozitorijumi, pa Domain i Application nisu menjani. Ograničenja čuva baza: UNIQUE oznaka godine, UNIQUE par (CourseId, AcademicYearId), strani ključevi i jedno aktivno angažovanje po korisniku i izvođenju. U kodu nema izuzetaka (ADR-0006): `SqliteStore.Create` vraća `Result`. ER model: [docs/baza/er-model.md](docs/baza/er-model.md), odluka: [ADR-0007](docs/adr/0007-trajno-cuvanje-sqlite-st-004.md).

Provera da podaci prežive restart (pokrenuti dvaput):

    dotnet run --project src/ConsoleUi -- --demo-baza

Prvi put upisuje godinu 2026/2027 i izvođenje, drugi put ih čita iz fajla `data/studium-demo.db` i odbija duplikat. Za novi početak obrisati taj fajl (nije u Git-u). Testovi: `dotnet test Solution.sln --filter "FullyQualifiedName~Persistence"`.

**Ograničenje:** Api i postojeći scenariji ST-004 i dalje koriste in-memory; SQLite je povezan u `--demo-baza`, `st-005-zamjena`, `--tok` (ceo tok sa početnim podacima, fajl `data/studium-tok.db`) i testovima. Nema migracija šeme.

### Pregled akademske godine (ST-004, tim 5)

Administrator za izabranu akademsku godinu vidi sva njena izvođenja: predmet, stanje, odgovornog nastavnika i oznaku za arhivirana izvođenja. Kod: `GetAcademicYearOverviewHandler` (`src/Application/Academic`), čitanje preko `ICourseOfferingRepository.ListByYearAsync` (memorijski i SQLite repozitorijum). Greške idu kroz `Result`: godina ne postoji, korisnik nije administrator. Godina bez izvođenja daje praznu listu i poruku "Za godinu ... nema izvođenja." Prikaz u tekstu: `AcademicYearOverviewText.Format`. Testovi: `dotnet test Solution.sln --filter "FullyQualifiedName~Overview"`.

### Pretraga izvođenja po stanju (ST-004, tim 5)

Administrator bira stanje (U pripremi, Aktivno, Završeno) i vidi sva izvođenja u tom stanju. Arhivirana izvođenja uključuje ili izostavlja parametrom `IncludeArchived`. Kod: `SearchOfferingsByStateHandler` i `SearchOfferingsByStateQuery` (`src/Application/Academic`), čitanje preko `ICourseOfferingRepository.ListByStateAsync` (memorijski i SQLite repozitorijum). Greške idu kroz `Result`: korisnik nije prijavljen, korisnik nije administrator, nepoznato stanje (poruka navodi dozvoljena stanja). Stanje bez izvođenja daje praznu listu (nikad `null`), a poruku „Nema izvođenja u stanju ..." ispisuje prikaz u demou. Demo: `dotnet run --project src/ConsoleUi -- --demo-pretraga`. Testovi: `OfferingSearchByStateTests` (13, memorijski repozitorijum) i `SqliteOfferingSearchByStateTests` (3, nad SQLite fajlom), pokreću se sa `dotnet test`.

### Dijagrami

- Važeći dijagrami za ST-004 i ST-005 (arhitektura i tok podataka, sa autorima delova): [arhitektura](docs/tim5/dijagram-arhitekture.drawio.png), [tok podataka (DFD)](docs/tim5/dijagram-toka-podataka.drawio.png). Oba PNG fajla sadrže izvorni draw.io dijagram. Timski dijagrami objedinjuju delove svih članova; svako je dao i proverio svoj deo. Posebni dijagrami delova: ST-005 odgovorni nastavnik (Magdalena Popović, `docs/tim5/st-005-arhitektura.drawio`, `docs/tim5/st-005-tok-podataka.drawio`), akademske godine (Andrej Stojadinov, `docs/5/`), uklanjanje osoblja (Iva Vukanović, `docs/tim5/st-005-uklanjanje-tok.png`).
- Rezultati testova (5.12.2026): [snimak ekrana](docs/tim5/st-004-rezultati-testova.png), ukupno 1539, neuspešnih 0

### Javni ugovori (šta ST-004 nudi drugima)

| Ugovor | Ko ga koristi | Šta vraća |
| --- | --- | --- |
| `ICourseOfferingLookup.HasActiveOfferings(courseId)` | ST-003 | da li predmet ima izvođenje u stanju Aktivno |
| `IOfferingStateReader.GetStateAsync(offeringId)` | ST-006 | stanje izvođenja ili `null` ako ne postoji |
| `IOfferingStatusReader.ListStatusesAsync(offeringIds)` | ST-007 | za svako postojeće izvođenje: stanje i da li je arhivirano; nepostojeća se preskaču, nikad `null` |
| `CourseOffering.Id` | ST-005, ST-006 | identifikator izvođenja |

**`IOfferingStatusReader` (za ST-007).** Vraća `OfferingStatus(OfferingId, State, IsArchived)`. Stanje (U pripremi, Aktivno, Završeno) i arhiviranost su odvojeni, kao u ST-004 i ST-091, pa pregled može da sakrije arhivirana izvođenja, a da i dalje prikaže završena. Implementacije: `InMemoryCourseOfferingRepository` (registrovana u `Program.cs`) i `SqliteCourseOfferingRepository`. Bez izuzetaka i bez `null` vrednosti.

Testovi ugovora:

    dotnet test Solution.sln --filter "FullyQualifiedName~OfferingStatusReaderTests"

### Dokumenti

- [ADR-0006: Result umesto izuzetaka](docs/adr/0006-result-umesto-izuzetaka.md)
- [Upotreba AI alata (Stefan Duka: Result, ugovori sa drugim timovima, demo toka, dijagrami)](docs/tim5/upotreba-ai-st004.md)
- [Upotreba AI alata (Nikola Gligić: trajno čuvanje i pregled godine)](docs/tim5/upotreba-ai-pregled-godine.md)
- [Upotreba AI alata (Andrej Stojadinov: pretraga izvođenja po stanju)](docs/tim5/upotreba-ai-st004-pretraga-po-stanju.md)
- [Upotreba AI alata (ST-005 odgovorni nastavnik)](docs/tim5/upotreba-ai-st005.md)
- [Upotreba AI alata (Iva Vukanović: saradnici na predmetu, ST-005)](docs/tim5/upotreba-ai-st005-saradnici.md)
- [Pravila za rad uz AI (tim 5)](docs/tim5/pravila-za-ai.md)
- [Upotreba AI alata (Sara Samardžić: ceo tok sa trajnim čuvanjem i početni podaci)](docs/tim5/upotreba-ai-tok-baza.md)
- [Plan tima 5](docs/tim5/plan.md)
- Timski dijagrami (ST-004 i ST-005, sa autorima delova): [arhitektura](docs/tim5/dijagram-arhitekture.drawio.png), [tok podataka](docs/tim5/dijagram-toka-podataka.drawio.png)
- [ST-005: Odgovorni nastavnik (pravila, dodela i zamena, pokretanje)](docs/tim5/st-005-odgovorni-nastavnik.md): administrator dodeljuje i menja odgovornog nastavnika; zamena je u jednoj transakciji, pa izvođenje nikad ne ostaje bez odgovornog; osoblje se bira iz stvarnih korisničkih naloga (`UserAccountDirectory`)
- [ST-004: Izvođenja predmeta (pravila, pokretanje, testovi)](docs/tim5/st-004-izvodjenja.md)
- [ST-004: Ceo tok sa trajnim čuvanjem i početnim podacima (pokretanje, odbijeni koraci, testovi)](docs/tim5/st-004-tok-baza.md)


## ST-005: Saradnici na predmetu

### Šta je urađeno
- Domain: koristi zajednički model `TeachingAssignment`, `Responsibility` (tim ST-007); angažovanje se ne briše, nego se označava kao uklonjeno
- Application: `AddCollaboratorHandler`, `RemoveCollaboratorHandler`, `ListStaffHandler`, `ITeachingStaffQueries`, interfejsi repozitorijuma i korisnika
- Infrastructure: InMemory repozitorijum angažovanja, privremeni `InMemoryUserDirectory`
- Testovi: 26 NUnit testova (uspešni i odbijeni slučajevi, konkurentno dodavanje, autorstvo pri uklanjanju, pravila za uklanjanje odgovornog nastavnika, regresija)

### Poslovni scenario
Odgovorni nastavnik dodaje i uklanja nastavnika ili asistenta na svom izvođenju i pregleda spisak saradnika. Ovlašćenje se proverava nad konkretnim izvođenjem; nalog mora biti aktivan, a uloga naloga mora odgovarati odgovornosti; završeno ili arhivirano izvođenje ne prima izmene; ponovljen zahtev ne pravi duplikat, a korisnik dobija poruku u kojoj ulozi je već angažovan.

Uklanjanje je soft delete: red se čuva sa `RemovedAt`/`RemovedBy`, pa autorstvo ranijih zapisa ostaje. Odgovornog nastavnika uklanja samo administrator, i to samo ako na izvođenju postoji još jedan odgovorni; odgovorni nastavnik ne može da ukloni sebe dok je jedini odgovorni.

Greške se vraćaju kao zajednički `Result` (`Domain.Common`), bez izuzetaka u poslovnim pravilima. Vreme uklanjanja dobija se spolja (`TimeProvider`).

### KT2, Sprint 1: šta je urađeno
- Uklanjanje saradnika (`RemoveCollaboratorHandler`): soft delete, red se čuva sa `RemovedAt`/`RemovedBy`, pa autorstvo ranijih zapisa ostaje
- Pravila uklanjanja: samo odgovorni nastavnik tog izvođenja uklanja; odgovornog nastavnika ne uklanja ovaj tok; završeno ili arhivirano izvođenje ne prima izmene; ponovo dodavanje uklonjenog saradnika je moguće
- Zajednički `Result` umesto izuzetaka: svi handleri vraćaju `Result` / `Result<T>` sa porukom greške
- Atomično dodavanje: `TryAddAsync` proverava i upisuje pod istim lock-om, pa dva istovremena zahteva ne prave duplikat (pokriveno testom konkurentnosti)
- Vreme spolja: `TimeProvider` umesto sistemskog sata, pa su testovi deterministički
- Ponovno korišćenje postojećeg `UserRole` iz `Application.Access` umesto duplikata
- Jasna poruka kad je korisnik već angažovan (navodi se trenutna uloga)
- Testovi: 23 NUnit testa; autorstvo pri uklanjanju je pokriveno posebnim testom
- Ispravke po pregledu PR-a #145 (Markov `TeachingAssignment.cs` vraćen nepromenjen)

### KT2, Sprint 2: šta je urađeno
- Demo scenario saradnika je u ConsoleUi (`St005Demo`): dodavanje, spisak, odbijeni slučajevi i uklanjanje, ukupno 9 koraka.
- Pokretanje: `dotnet run --project src/ConsoleUi -- --demo-st005`
- Poslovne greške se vraćaju kroz `Result`, bez izuzetaka i bez try/catch.
- Ukupno 23 NUnit testa za saradnike.

### KT2, Sprint 3: usklađeno upravljanje nastavnim osobljem
- Odgovornog nastavnika uklanja samo administrator; odgovorni nastavnik uklanja nastavnike i asistente.
- Odgovorni nastavnik ne može da ukloni sebe dok je jedini odgovorni; ni administrator ne uklanja jedinog odgovornog.
- Pravila i poruke za odgovornog nastavnika se ne dupliraju: poziva se `ResponsibleTeacherRules.CheckRemoval`, a objašnjenje daje `ResponsibleTeacherMessages.Explain`, isto kao u delu za dodelu i zamenu.
- Provera administratora: `ITeachingStaffQueries.IsAdministratorAsync`.
- Uklonjeni zapis ostaje sačuvan sa `RemovedBy`/`RemovedAt` i posle ponovnog pokretanja (SQLite).
- Demo sa bazom: `dotnet run --project src/ConsoleUi -- st-005-uklanjanje`
- Testovi: 26 NUnit testova za saradnike (`Class:CollaboratorTests`).
- Dijagram toka i tabela pravila: [docs/tim5/st-005-saradnici-uklanjanje.md](docs/tim5/st-005-saradnici-uklanjanje.md)

### Granica pristupa
Ovlašćenje se proverava u Application sloju pri svakoj operaciji (`AddCollaboratorHandler`, `RemoveCollaboratorHandler` i `ListStaffHandler` preko `ITeachingStaffQueries`), a ne u korisničkom interfejsu.

### Preostali rad (KT2)
- Atomičnost kroz `StaffLock` i konkurentni test na nivou celog sistema (dodavanje je već atomično u repozitorijumu preko `TryAddAsync`)
- Povezivanje sa pravim korisnicima (ST-001/002) umesto privremenog `IUserDirectory`
- Povezivanje sa `Api` i autentifikovanim identitetom (ConsoleUi za sada ima samo demo scenario)

### Zavisnosti od drugih delova
- ST-004 (izvođenja): `ICourseOfferingRepository`, stanje izvođenja, zajednički `Result`
- ST-001/002 (korisnici, prijava): uloga i aktivnost naloga (`IUserDirectory`)
- ST-005 odgovorni nastavnik (SD): dodela odgovornog nastavnika; u testovima je simulirana
- Ostali delovi (ST-006, ST-008, ST-009, ST-011) koriste `ITeachingStaffQueries` za proveru prava

### Trenutno stanje (važno)
Za ST-005 (deo "saradnici") implementiran je **in-memory tok** (dodavanje, pregled i uklanjanje saradnika na izvođenju). Tok se može pokazati kroz demo u ConsoleUi (`--demo-st005`), ali **nije povezan** sa `Api` ni sa autentifikovanim identitetom. U `Program.cs` su dodate dve grane za pokretanje demoa (`--demo-st005` i `st-005-uklanjanje`).

Pojedinačni dijagrami su uklonjeni jer se na vežbama tražio zajednički dijagram tima.

## ST-009 i ST-010: Nastavni materijali i njihova organizacija

Nastavno osoblje izvođenja kreira materijal, menja naziv i opis, prilaže datoteke, dodaje spoljne veze, objavljuje i povlači materijal i kreira fascikle i podfascikle. Delimična in-memory implementacija; nisu kompletni ni ST-009 ni ST-010 (videti *Ograničenja*). Poslovni scenario, pravila i preostali rad: [poslovni-scenario.md](docs/st-009-st-010/poslovni-scenario.md).

### Pokretanje

```bash
dotnet run --project src/ConsoleUi -- st-009-010   # ST-009 materijali i ST-010 fascikle i struktura (radi i st-009)
dotnet run --project src/Api                       # HTTP endpointi (tabela ispod)
dotnet test Solution.sln --filter "FullyQualifiedName~Material|FullyQualifiedName~Attachment"
```

Konzolni scenario radi sa sintetičkim nastavnikom i izvođenjem; prilozi se čuvaju u privremenom direktorijumu (`studium-consoleui-attachments`), a podaci o njima u memoriji.

### Urađeno

- **Domain:** `Material` (nacrt, objavljen, povučen), `MaterialAttachment`, `MaterialExternalLink`; ST-010: `MaterialFolder` (fascikla).
- **Application:** `CreateMaterialHandler`, `UpdateMaterialDetailsHandler`, `PublishMaterialHandler`, `WithdrawMaterialHandler`, `UploadMaterialAttachmentsHandler` i `AttachFileToMaterialHandler`, `RemoveMaterialAttachmentHandler`, `AddMaterialExternalLinkHandler`, `RemoveMaterialExternalLinkHandler`; za čitanje `ListMaterialsForStaffHandler`, `GetMaterialForStaffHandler`, `ListPublishedMaterialsForStudentHandler`, `GetMaterialDetailsHandler`, `DownloadMaterialAttachmentHandler`; `AttachmentUploadPolicy` (tip i veličina priloga); ST-010: `CreateMaterialFolderHandler`, `RenameMaterialFolderHandler` (preimenovanje fascikle), `MoveMaterialToFolderHandler` (premeštanje materijala), za čitanje `GetMaterialStructureForStaffHandler` (stablo fascikli i materijala).
- **Portovi:** `IMaterialRepository`, `IMaterialAttachmentRepository`, `IAttachmentFileStorage`, `IMaterialExternalLinkRepository`, `IOfferingStaffChecker`; ST-010: `IMaterialFolderRepository`.
- **Infrastructure:** InMemory repozitorijumi (za fascikle `InMemoryMaterialFolderRepository`), `LocalDiskAttachmentFileStorage` ([ADR-0001](docs/adr/0001-skladistenje-priloga-materijala.md)), privremeni `InMemoryOfferingStaffChecker`.
- **Api:** `MaterialEndpoints` (kreiranje, lista za studenta, otpremanje, preuzimanje i uklanjanje priloga, uklanjanje veze); `MaterialFolderEndpoints` (ST-010: kreiranje i preimenovanje fascikle, premeštanje materijala i čitanje strukture); registracija u `src/Api/Program.cs`.
- **ConsoleUi:** `St009St010Scenario` sa formama za kreiranje (sa izborom fascikle, ST-010), izmenu, otpremanje, spoljnu vezu, uklanjanje priloga i veza, objavu i povlačenje, listom za studenta, formama za kreiranje i preimenovanje fascikle, akcijom „Premesti u…” za materijal i prikazom strukture za nastavnika, sa opcijom za novu podfasciklu (ST-010).
- **Greške:** slučajevi upotrebe vraćaju `MaterialResult` umesto izuzetaka ([ADR-0005](docs/adr/0005-material-result-umesto-izuzetaka-st-009.md)); preostali `NotSupportedException` u `ByteCountingStream` naveden je kao otvoreno pitanje u ADR-0005.

### HTTP endpointi

| Ruta | Namena | Ishodi |
| --- | --- | --- |
| `POST /offerings/{offeringId}/materials` | kreiranje materijala (nacrt) u korenu ili, uz opcioni `folderId`, u fascikli (ST-010) | `201`; `400` neispravan unos ili je `folderId` `null`; `403` nije osoblje izvođenja; `404` fascikla ne postoji na tom izvođenju |
| `POST /materials/{materialId}/attachments` | otpremanje jedne ili više datoteka | `201`; `200` ako deo datoteka nije sačuvan (te datoteke imaju `saved: false` i prazan `attachment`); `400`; `403`; `404` |
| `DELETE /materials/{materialId}/attachments/{attachmentId}` | uklanjanje priloga | `204`; `400`; `403`; `404` |
| `DELETE /materials/{materialId}/links/{linkId}` | uklanjanje spoljne veze | `204`; `400`; `403`; `404` |
| `GET /offerings/{offeringId}/materials` | lista objavljenih materijala za studenta izvođenja | `200`; `403` nije aktivan student izvođenja |
| `GET /materials/{materialId}/attachments/{attachmentId}` | preuzimanje priloga (osoblje ili student izvođenja) | `200`; `403`; `404`; `500` greška čitanja datoteke |
| `POST /offerings/{offeringId}/material-folders` | ST-010: kreiranje fascikle u korenu izvođenja ili, uz opcioni `parentFolderId`, u nadređenoj fascikli | `201`; `400` prazan naziv ili je `parentFolderId` `null`; `403` nije osoblje izvođenja; `404` nadređena fascikla ne postoji na tom izvođenju; `409` naziv ili mesto već zauzeto |
| `PUT /material-folders/{folderId}/name` | ST-010: preimenovanje fascikle (telo `{"name": "..."}`) | `200`; `400` prazan naziv; `403` nije osoblje izvođenja; `404` fascikla ne postoji; `409` naziv već zauzet na tom nivou |
| `PUT /materials/{materialId}/folder` | ST-010: premeštanje materijala u fasciklu (telo `{"folderId": "..."}`) ili u koren izvođenja (`folderId` je izričito `00000000-0000-0000-0000-000000000000`, `MaterialFolder.RootId`) | `204`; `400` `folderId` nije poslat ili je `null`; `403` nije osoblje izvođenja materijala; `404` materijal ne postoji ili fascikla ne postoji na izvođenju materijala; `409` drugi zahtev je u međuvremenu izmenio materijal |
| `GET /offerings/{offeringId}/material-folders` | ST-010: struktura fascikli i materijala za nastavnika, sa stanjem objave | `200`; `403` nije osoblje izvođenja; `500` neispravni podaci o fasciklama |

Bez prijavljenog korisnika svaki zahtev dobija `401`. Identitet za sada daje demo prijava tima ST-006 (samo Development), dok ST-002 ne doda pravu prijavu. Greške prevodi `MaterialEndpoints.ToHttp`, a za fascikle `MaterialFolderEndpoints.ToHttp`.

### Poslovna pravila

- Materijal pripada konkretnom izvođenju predmeta; naziv je obavezan, opis nije. Novi materijal je nacrt.
- Uređivati sme samo nastavno osoblje tog izvođenja; pravo se proverava u Application sloju nad konkretnim zapisom.
- Objavljuje se nacrt ili povučen materijal; objava se odbija ako nekom prilogu nedostaje datoteka.
- Dozvoljeni tipovi i najveća veličina priloga su u `src/Api/appsettings.json` (`MaterialAttachments`, [ADR-0002](docs/adr/0002-ogranicenje-tipa-i-velicine-priloga.md)). Konfiguraciju proverava `AttachmentUploadPolicy.Create`; neispravna konfiguracija (kod `konfiguracija.neispravna`) zaustavlja pokretanje.
- Neuspelo slanje ne prijavljuje uspeh i ne ostavlja zapis priloga bez datoteke.
- Spoljna veza mora biti puna adresa.
- Izmena materijala se čuva samo ako ga niko nije izmenio posle učitavanja (`Material.Version`); inače se odbija (kod `materijal.zastarela_verzija`), a ranija izmena ostaje.
- Odbijena operacija ne menja prethodno važeće stanje.

### Integracija sa drugim delovima

| Deo | Smer | Interfejs | Status |
| --- | --- | --- | --- |
| ST-002 prijava | ST-009 koristi | identitet korisnika (`ClaimTypes.NameIdentifier`) | privremeno demo prijava ST-006 |
| ST-005 nastavnici i saradnici | ST-009 koristi | `IOfferingStaffChecker` | privremeni `InMemoryOfferingStaffChecker`; interfejs ST-005 postoji (`ITeachingStaffQueries`), nedostaje naš adapter |
| ST-006 upis studenata | ST-009 koristi | članstvo studenta u izvođenju (`IMembershipReader` iz ST-018) | povezano u API-ju (`EnrollmentMembershipReader`) |
| ST-010 organizacija materijala | ST-010 koristi ST-009 | `Material.Id` | planirano; urađeno kreiranje fascikle u korenu izvođenja (HTTP i ConsoleUi), kreiranje podfascikle (HTTP i ConsoleUi), preimenovanje fascikle (HTTP i ConsoleUi), izbor fascikle pri kreiranju materijala (HTTP i ConsoleUi), premeštanje materijala (HTTP i ConsoleUi) i prikaz strukture za nastavnika (HTTP i ConsoleUi) |

### Ograničenja

- Izmena, objava i povlačenje materijala i dodavanje spoljne veze imaju samo konzolni ulaz (nema HTTP endpointa).
- Detalji materijala za studenta nemaju HTTP endpoint; `MaterialDetailsView` i `AttachmentDownloadView` nisu uključeni u konzolni scenario.
- U API-ju uređivanje materijala i fascikli za sada vraća `403`, jer privremeni `InMemoryOfferingStaffChecker` nema angažovanja. Potreban interfejs tima ST-005 već postoji (`ITeachingStaffQueries.IsStaffOnOfferingAsync`); nedostaje naš adapter koji ga povezuje sa `IOfferingStaffChecker`.
- ST-010: uklanjanje fascikle, promena redosleda, premeštanje fascikli i prikaz studentu nisu implementirani. Preimenovanje menja samo naziv fascikle, ne i njeno mesto.
- Podaci su u memoriji i gube se po zaustavljanju; datoteke priloga su na lokalnom disku.

### Dijagrami i dokumenti

- [Arhitektura](docs/st-009-st-010/dijagram-arhitekture.png) ([izvor](docs/st-009-st-010/dijagram-arhitekture.drawio)), [tok podataka (DFD nivo 1)](docs/st-009-st-010/dfd.png) ([izvor](docs/st-009-st-010/dfd.drawio))
- [Poslovni scenario ST-009 i ST-010](docs/st-009-st-010/poslovni-scenario.md)
- [ADR-0001](docs/adr/0001-skladistenje-priloga-materijala.md), [ADR-0002](docs/adr/0002-ogranicenje-tipa-i-velicine-priloga.md), [ADR-0003 (predlog)](docs/adr/0003-model-podataka-nastavnih-materijala.md), [ADR-0005](docs/adr/0005-material-result-umesto-izuzetaka-st-009.md)

## Tim 8: ST-013 i ST-014 (pregled pristiglih radova i povratna informacija)

Dijagrami: [arhitektura](docs/tim8/ST-013_ST-014_arhitektura.png), [tok podataka (DFD nivo 1)](docs/tim8/ST-013_ST-014_DFD.png).

### Šta radi (ST-013)

Nastavno osoblje za izabrani zadatak dobija tri odvojene liste: **Bez predaje**, **Nepregledano** i **Pregledano**. Uz liste dobija i brojače. Liste nastaju povezivanjem članstva i predaja, bez praznih fiktivnih radova. Važeća predaja je poslednja evidentirana (ST-012). Brojači se računaju iz istih listi, pa uvek odgovaraju njihovoj dužini.

| Sloj | Kod |
| --- | --- |
| Application | `src/Application/Submissions/SubmissionOverviewService.cs`, `TaskSubmissionReview.cs` (klasifikator i brojači), portovi u `SubmissionReviewPorts.cs` i `IStaffAccessChecker.cs` |
| Infrastructure | `src/Infrastructure/Submissions/InMemorySubmissionReviewStore.cs` (zadaci, članstvo, predaje, stanja), `EngagementStaffAccessChecker.cs` (pravo iz angažovanja) |
| Api | `src/Api/Submissions/SubmissionReviewEndpoints.cs`, registracija u `src/Api/Program.cs` |
| ConsoleUi | `src/ConsoleUi/Scenarios/St013Scenario.cs` |
| Demo podaci | `src/Infrastructure/Demo/SubmissionReviewDemo.cs` (10 studenata, 7 predaja, 4 pregledane; stalni ID-jevi) |

### Povezanost sa drugim delovima

| Port (ST-013) | Izvor | Stanje |
| --- | --- | --- |
| `IStaffAccessChecker` | angažovanje (ST-005, `IStaffOfferingsReader` iz US-7.2) | povezano: `EngagementStaffAccessChecker` |
| identitet korisnika | sesija (US-7.5, `Authorization: Bearer`) | povezano: endpointi koriste politiku `StudiumSessionOnly` |
| `IReviewTaskReader` | zadaci (ST-011) | adapter `AssignmentReviewTaskReader` nad `IAssignmentRepository`; u Api-ju još memorijski |
| `IOfferingStudentReader` | članstvo (ST-006) | adapter `OfferingStudentReaderAdapter` nad `IEnrollmentRepository`; u Api-ju još memorijski |
| `ISubmittedWorkReader` | predaje (ST-012) | memorijski adapter; `ISubmissionRepository` ST-012 nema čitanje svih predaja zadatka |
| `IReviewStatusReader` | pregledi (ST-014) | povezano: `PublishedReviewStatusReader` čita objavljene preglede; demo stanja iz memorijskog skladišta važe dok za predaju nema objavljenog pregleda |

Nastavnik, odgovorni nastavnik i asistent sa aktivnim angažovanjem na izvođenju zadatka imaju pristup. Uklonjeno angažovanje, drugo izvođenje i student dobijaju `403`.

### Ponovljivo pokretanje

Iz korena repozitorijuma (.NET 8 SDK):

```bash
dotnet restore Solution.sln
dotnet build Solution.sln
dotnet test Solution.sln
```

Samo testovi ST-013. Projekat koristi Microsoft Testing Platform, pa filter ide posle `--`. Klasičan `--filter` bez `--` se ne primenjuje i pokreće sve testove.

```bash
dotnet test tests/Tests/Tests.csproj -- --filter "FullyQualifiedName~SubmissionReview|FullyQualifiedName~SubmissionOverview|FullyQualifiedName~SubmissionAccessPolicy|FullyQualifiedName~EngagementStaffAccess"
```

**Konzola:**

```bash
dotnet run --project src/ConsoleUi -- st-013
```

Očekivani ispis (uvek isti, podaci su sintetički):

```text
STUDIUM | ST-013: pregled pristiglih radova (sintetički podaci u memoriji)
Bez predaje: 3
  Student 8 | nema predaje | bez predaje
  Student 9 | nema predaje | bez predaje
  Student 10 | nema predaje | bez predaje
Nepregledano: 3
  Student 5 | predato 01.12.2026. 20:05 UTC | nepregledano | https://example.test/rad-5
  Student 6 | predato 01.12.2026. 20:06 UTC | nepregledano | https://example.test/rad-6
  Student 7 | predato 01.12.2026. 20:07 UTC | nepregledano | https://example.test/rad-7
Pregledano: 4
  Student 1 | predato 01.12.2026. 20:01 UTC | pregledano (Accepted)
  Student 2 | predato 01.12.2026. 20:02 UTC | pregledano (Accepted)
  Student 3 | predato 01.12.2026. 20:03 UTC | pregledano (Accepted)
  Student 4 | predato 01.12.2026. 20:04 UTC | pregledano (NeedsRevision)
```

**API:** pokreni API u Development okruženju. Profil iz `launchSettings.json` ga već postavlja.

```bash
dotnet run --project src/Api --urls http://127.0.0.1:5213
```

Pri pokretanju API u terminal ispisuje `Demo token sesije nastavnika (samo Development): <token>`. Demo nastavnik je angažovan na ERS-u, a demo zadatak `13000000-0000-0000-0000-000000000001` je na tom izvođenju. U drugom terminalu:

```bash
curl -H "Authorization: Bearer <token>" http://127.0.0.1:5213/api/zadaci/13000000-0000-0000-0000-000000000001/pregled-predaja
curl -H "Authorization: Bearer <token>" http://127.0.0.1:5213/api/predaje/13000000-0000-0000-0002-000000000005
```

Prvi zahtev vraća `counts` `{ withoutSubmission: 3, unreviewed: 3, reviewed: 4 }` i tri liste. Kod studenata bez predaje polja predaje su `null`. Svaki red ima ime studenta, vreme predaje (`submittedAt`) i stanje (`state`: `bez-predaje`, `nepregledano` ili `pregledano`). Drugi zahtev otvara predaju studenta 5. Bez tokena oba zahteva vraćaju `401`. Sa tokenom asistentkinje, koja je uklonjena sa ERS-a, vraćaju `403`. Za nepoznat zadatak ili predaju vraćaju `404`. Podaci su u memoriji i resetuju se pri svakom pokretanju.

**Filter:** dodaj `?filter=bez-predaje`, `?filter=nepregledano` ili `?filter=pregledano`. Odgovor tada ima samo jednu listu (`items`), a `counts` i dalje sadrži sva tri brojača. Velika i mala slova nisu bitna. Nepoznata ili prazna vrednost filtera vraća `400`.

```bash
curl -H "Authorization: Bearer <token>" "http://127.0.0.1:5213/api/zadaci/13000000-0000-0000-0000-000000000001/pregled-predaja?filter=nepregledano"
```

### ST-014: povratna informacija o radu

Model je `PregledRada` (stanja Nacrt i Objavljen, ishodi Prihvaćen i Potrebna dorada). Pregled se odnosi na konkretnu predaju (`RadId` = ID predaje).

| Endpoint | Ko sme | Ishodi |
| --- | --- | --- |
| `POST /api/reviews/drafts` | nastavno osoblje angažovano na izvođenju predaje; postojeći nacrt menja samo njegov autor | 200, 400, 401, 403, 404, 409 |
| `POST /api/reviews/publish` | autor nacrta, ako je i dalje angažovan | 200, 400, 401, 403, 404, 409 |
| `GET /api/reviews/{radId}` | student vlasnik predaje i angažovano osoblje; vidi se samo objavljen pregled | 200, 401, 403, 404 |

Pravo pristupa proverava `ReviewAccessGuard` u Application sloju (predaja → zadatak → izvođenje → `IStaffAccessChecker`), pa ga endpoint ne može zaobići. Novi rok je obavezan i u budućnosti za ishod Potrebna dorada, a zabranjen za Prihvaćen. Ishod se šalje kao tekst (`"Prihvacen"`, `"PotrebnaDorada"`).

Kod: `src/Domain/Reviews`, `src/Application/Reviews`, `src/Infrastructure/Reviews`, `src/Api/Reviews/ReviewEndpoints.cs`.

Nije povezano: dorada kao nova verzija predaje (`Application/Reviews/Dorada`, `VerzijaPredaje`, `PregledVerzije`). Handleri postoje i testirani su, ali vode sopstvenu evidenciju verzija predaje pored ST-012 i nemaju implementaciju portova `IDoradaRepository` i `IZadatakStatusReader`.

### Otvorena pitanja

- Da li za zadatak na tuđem izvođenju vratiti `403` ili `404`? `403` otkriva da zadatak postoji. ST-007 za tuđ predmet vraća `404`.
- ST-012 treba da ponudi čitanje svih predaja zadatka, da bi `ISubmittedWorkReader` mogao da čita njihovu evidenciju. To je promena njihovog ugovora i treba je dogovoriti sa njima.
- Dorada: da li nova verzija rada ide kroz evidenciju predaja ST-012 (nova predaja uz novi rok) ili kroz zaseban model `VerzijaPredaje`? Od toga zavisi povezivanje `PredajDoraduHandler`. `OdobriDoraduHandler` se preklapa sa objavom pregleda sa ishodom Potrebna dorada.
- Nacrt pregleda pripada prvom nastavniku koji ga sačuva; drugi angažovani nastavnik ne može da ga menja ni objavi. Da li je to namera?

## ST-002: Čuvanje korisnika i lozinki

Pri `dotnet run --project src/Api` i pokretanju iz Visual Studija nalozi se čuvaju u `src/Api/App_Data/st-002/korisnici.json` (podešavanje `Users:JsonFilePath` u `launchSettings.json`) i ostaju posle ponovnog pokretanja. Bez tog podešavanja, kao u testovima, skladište je u memoriji.

- Korisničko ime je jedinstveno bez razlike u veličini slova.
- Lozinka se čuva samo kao PBKDF2-SHA256 heš sa solju (`IPasswordHasher`, `User.SetPasswordHash`).
- Neispravan fajl zaustavlja pokretanje API-ja uz poruku i ne prepisuje se.
- Prijava, odjava i promena lozinke nisu deo ovog dela.

Kod: `src/Domain/Users/User.Password.cs`, `src/Application/Users/IPasswordHasher.cs`, `src/Infrastructure/Security/Pbkdf2PasswordHasher.cs`, `src/Infrastructure/Users/JsonUserRepository.cs`, `src/Api/Users/UserStorageExtensions.cs`. Odluka: [ADR-0009](docs/adr/0009-cuvanje-korisnika-i-lozinki.md).

## ST-001: Registracija korisnika i verifikacija email adrese


### Šta je urađeno (obuhvaćeni deo ST-001)

**US-1.1 — Registracija korisnika**
- **Domain:** model korisnika (`src/Domain/Users/User.cs`) sa osnovnim podacima, ulogom i domenskim invarijantama.
- **Application:** komanda i handler za registraciju korisnika (`src/Application/Users/CreateUserCommand.cs`, `CreateUserHandler.cs`) sa proverom validnosti podataka i jedinstvenosti korisnika.
- **Infrastructure:** memorijsko skladište korisnika (`src/Infrastructure/Users/`).
- **Api:** HTTP endpoint za kreiranje korisnika u `src/Api/Users/UserEndpoint.cs` i registracija servisa u `src/Api/Program.cs`.
- **Testovi:** jedinični i aplikacioni testovi u `tests/Tests/Application/CreateUserHandlerTests.cs`.

**US-1.7 — Unos i potvrda email adrese**
- **Domain:** proširenje entiteta korisnika (`src/Domain/Users/User.Email.cs`) za dodelu email adrese, upravljanje statusom potvrde i validaciju verifikacionog toka.
- **Application:** komande i handleri za dodelu email adrese (`SetUserEmailCommand.cs`, `SetUserEmailHandler.cs`) i potvrdu email adrese (`ConfirmUserEmailCommand.cs`, `ConfirmUserEmailHandler.cs`).
- **Api:** REST rute `POST /users/{userId}/email` i `POST /users/{userId}/email/confirm` u `src/Api/Users/UserEndpoint.cs` i DI registracije u `src/Api/Program.cs`.
- **Testovi:** testovi uspešnih i odbijenih ishoda verifikacije u `tests/Tests/Application/UserEmailConfirmationTests.cs`.

### Poslovna pravila

- **Obaveznost i ispravnost podataka:** kreiranje korisnika zahteva validne ulazne podatke i dodeljenu ulogu; neispravan unos se odbija pre upisa.
- **Jedinstvenost naloga:** sistem ne dozvoljava registraciju duplikata korisnika niti dodelu već zauzete email adrese; pokušaj dupliranja vraća kontrolisanu grešku bez izmene postojećeg stanja.
- **Tok verifikacije email adrese:**
  - Unosom email adrese preko `POST /users/{userId}/email` adresa se povezuje sa korisnikom u nepotvrđenom stanju i generiše se verifikacioni tok.
  - Potvrda preko `POST /users/{userId}/email/confirm` uspeva isključivo za postojećeg korisnika uz ispravan verifikacioni kod.
  - Pogrešan kod, nepostojeći `userId` ili nevalidno stanje naloga vraćaju odgovarajući HTTP status greške (`400 Bad Request` / `404 Not Found` / `409 Conflict`), bez neuhvaćenih izuzetaka (`500`).

### Javni API ugovori

| Ruta | Namena | Očekivani ishodi |
| --- | --- | --- |
| `POST /users` | Registracija novog korisnika (US-1.1) | `200 OK` / `201 Created` sa podacima korisnika; `400` / `409` za neispravan unos ili duplikat |
| `POST /users/{userId}/email` | Dodela email adrese korisniku i pokretanje verifikacije (US-1.2) | `200 OK`; `400` za nevalidan format emaila; `404` ako korisnik ne postoji; `409` za duplikat |
| `POST /users/{userId}/email/confirm` | Potvrda dodeljene email adrese verifikacionim kodom (US-1.2) | `200 OK`; `400` za pogrešan kod ili neispravno stanje; `404` ako korisnik ne postoji |

### Integracija sa drugim delovima

| Deo | Smer | Veza / napomena | Status |
| --- | --- | --- | --- |
| Ostali delovi ST-001 | Dopuna istog zahteva | Izmena podataka profila, deaktivacija/aktivacija naloga i trajno skladište | van obima ovog dela |
| ST-002 prijava i sesije | ST-002 koristi ST-001 | Identitet i uloga registrovanog korisnika služe kao osnova za autentifikaciju | planirano |
| ST-005 saradnici na predmetu | ST-005 koristi ST-001 | Provera postojanja, uloge i aktivnosti naloga umesto privremenog `InMemoryUserDirectory` | planirano |
| ST-007 početni pregled | ST-007 koristi ST-001 | Povezivanje korisničkog naloga i statusa aktivnosti sa pregledom izvođenja | planirano |

### Ograničenja (šta nije deo ovog koda)

- **Nije kompletan ST-001:** obuhvaćeni su isključivo registracija korisnika (US-1.1) i unos/potvrda email adrese (US-1.2); ostale funkcionalnosti iz specifikacije ST-001 nisu implementirane u ovom delu.
- **Memorijsko čuvanje podataka:** korisnici i stanja verifikacije čuvaju se isključivo u memoriji tokom rada aplikacije; po zaustavljanju servera podaci se gube (trajna baza nije povezana).
- **Bez eksternog SMTP servisa:** slanje stvarnih email poruka korisnicima nije implementirano; verifikacija se odvija kroz aplikacioni i API sloj.
- **Bez konzolnog ulaza (`ConsoleUi`):** funkcionalnosti su izložene isključivo kroz `Api` sloj.

### Pokretanje i provera

```powershell
dotnet build Solution.sln --configuration Release
dotnet exec tests\Tests\bin\Release\net8.0\Tests.dll
```

Pokretanje API servera za ručnu proveru ruta (`/users`, `/users/{userId}/email`, `/users/{userId}/email/confirm`):

```powershell
dotnet run --project src\Api\Api.csproj --configuration Release
```

## Tim 6: ST-017 Obaveštenja i ST-018 Pretraga sadržaja

### Pokretanje

```bash
dotnet run --project src/ConsoleUi -- st-017   # obaveštenja: objava zadatka, pregled rada, promena roka, otvaranje
dotnet run --project src/ConsoleUi -- st-018   # pretraga: student i nastavnik pretražuju isti katalog
dotnet run --project src/Api                    # API, korisnik se bira zaglavljem X-Demo-UserId
dotnet test
```

### ST-017: Obaveštenja (US-01 – US-08)

Student dobija obaveštenje kada se na predmetu na koji je aktivno upisan objavi zadatak (US-04) ili promeni rok zadatka (US-02); autor rada dobija obaveštenje kada mu je pregled objavljen (US-03). Svako obaveštenje ima ključ događaja, pa isti događaj ne pravi duplikat za istog primaoca. Korisnik vidi samo svoja obaveštenja, najnovija prva (`GET /api/notifications`), može da ih označi kao pročitana (`POST /api/notifications/{id}/read`) i da otvori izvor (`POST /api/notifications/{id}/open`). Pri otvaranju se proverava trenutno stanje: ako je sadržaj povučen ili korisnik više nema pristup predmetu, vraća se razlog umesto izvora. Očekivani neuspeh se ne prijavljuje izuzetkom: koriste se `Result`, `true`/`false`, broj kreiranih obaveštenja i ishod sa razlogom.

Kod: `src/Domain/Notifications`, `src/Application/Notifications`, `src/Infrastructure/Notifications`, `src/Api/Controllers/NotificationsController.cs`. Testovi: `tests/Tests/Domain/NotificationTests.cs`, `tests/Tests/Application/*Notif*Tests.cs`, `tests/Tests/Infrastructure/InMemoryNotificationRepositoryTests.cs`, `tests/Tests/Api/NotificationsApiTests.cs`, `tests/Tests/Api/OpenNotificationApiTests.cs`.

### ST-018: Pretraga sadržaja (US-09 – US-16)

Jedna pretraga (`GET /api/search?q=…&offeringId=…&types=…`) prolazi kroz izvođenja, materijale, zadatke i obaveštenja; svaki izvor implementira isti port `ISearchableContentSource`, a `SearchContentHandler` spaja rezultate. Student vidi samo sadržaj izvođenja na koja je upisan i samo objavljene zadatke; nastavnik vidi i svoje nacrte (`ContentAccessPolicy`, članstvo iz upisa preko `EnrollmentMembershipReader`, uloga preko `IUserRoleReader`; nepoznat korisnik se tretira kao student). Prazan upit ili nepoznata vrsta sadržaja vraća poruku o grešci (`SearchQuery.TryCreate`), bez izuzetka.

Kod: `src/Domain/Search`, `src/Application/Search`, `src/Application/Access`, `src/Infrastructure/Search`, `src/Infrastructure/Access`, `src/Api/Controllers/SearchController.cs`. Testovi: `tests/Tests/Domain/SearchQueryTests.cs`, `tests/Tests/Application/ContentAccessPolicy*Tests.cs`, `tests/Tests/Application/SearchContentHandlerTests.cs`, `tests/Tests/Infrastructure/*SearchSource*Tests.cs`, `tests/Tests/Api/SearchApiTests.cs`.

### Dijagrami

Arhitektura i tok podataka za ST-017 i ST-018: `docs/6/`.
