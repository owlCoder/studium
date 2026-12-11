# STUDIUM

**STUDIUM** je studentski projekat iz predmeta **Elementi razvoja softvera (ERS)**, Fakultet tehniÄkih nauka, Univerzitet u Novom Sadu. Cilj je razvoj informacionog sistema za podrÅ¡ku nastavi i studentskom radu.

Polazni dokument projekta je specifikacija sa funkcionalnim zahtevima **ST-001â€“ST-100**. Ona definiÅ¡e oÄekivano ponaÅ¡anje, poslovna pravila i primere. Kod iz ovog repozitorijuma **nije kompletna implementacija** specifikacije.

## Å ta je pripremljeno

PoÄetni Å¡ablon, napravljen po uzoru na nastavni primer Loggerâ€“Blogger, sadrÅ¾i:

| Projekat | Odgovornost |
| --- | --- |
| `Domain` | Domenski entiteti i invarijante; ne zavisi od drugih projektnih slojeva |
| `Application` | SluÄajevi upotrebe, portovi (interfejsi) i izlazni modeli |
| `Infrastructure` | TehniÄke implementacije portova; na poÄetku memorijski adapter |
| `Api` | Minimalni HTTP ulaz i composition root |
| `ConsoleUi` | Jednostavan konzolni ulaz za demonstraciju istog sluÄaja upotrebe |
| `Tests` | NUnit/Moq testovi domena, aplikacionog sloja i adaptera |

PriloÅ¾eni **demo katalog predmeta** prikazuje tok `API/ConsoleUi â†’ Application â†’ Domain` i koriÅ¡Ä‡enje interfejsa umesto zavisnosti od konkretne infrastrukture. Endpoint `/demo/courses` i demo podaci **nisu kompletna implementacija ST-003**: nema Äuvanja u bazi, ureÄ‘ivanja predmeta, prijavljivanja korisnika niti provere ovlaÅ¡Ä‡enja.

## Pretraga i prikaz predmeta (ST-003, tim 9)

Korisnik moÅ¾e da pretraÅ¾i katalog predmeta po oznaci i nazivu i da otvori detalje jednog predmeta. Svaki ishod je `Result`: uspeh sa podacima ili neuspeh sa Å¡ifrom razloga, koju API prevodi u odgovarajuÄ‡i HTTP status.

### Pretraga predmeta

`GET /courses?query=ers` pretraÅ¾uje katalog po oznaci i nazivu predmeta (bez razlike izmeÄ‘u velikih i malih slova) i vraÄ‡a `Id`, `Code`, `Name`, `Description` i `IsActive`, sortirano po oznaci.

- Upit se trimuje; prazan ili izostavljen `query` vraÄ‡a ceo katalog.
- Upit duÅ¾i od 100 znakova (posle trimovanja) se odbija, a izvor podataka se ne poziva.
- Prazna lista rezultata je uspeh, a pad izvora podataka je neuspeh.
- Deaktiviran predmet se ne briÅ¡e i prikazuje se sa `IsActive = false`, pa ranije evidencije ostaju saÄuvane.

### Prikaz predmeta

`GET /courses/{id}` vraÄ‡a detalje predmeta (`CourseDetails`). Predmet koji ne postoji vraÄ‡a 404.

### Obrada greÅ¡aka

`SearchCoursesHandler` i `GetCourseHandler` ne prijavljuju neuspeh izuzetkom ni `null` vrednoÅ¡Ä‡u, nego vraÄ‡aju `Result` sa Å¡ifrom iz `CourseErrorCodes` (ADR-0006). `try/catch` postoji samo oko poziva izvora podataka (`ICourseReader`). Mapiranje u HTTP radi `CourseErrorResults`:

- `CourseNotFound` â€“ 404 Not Found
- `QueryTooLong` â€“ 400 Bad Request
- `CoursesUnavailable` â€“ 500 Internal Server Error
- `RequestCancelled` â€“ 499 (postojeÄ‡a projektna konvencija)

Telo odgovora greÅ¡ke je `{ "error": "poruka", "code": "Å¡ifra" }`. Izmena predmeta (`PUT`) koristi zaseban `CourseUpdateErrorResults`.

### ÄŒitanje iz zajedniÄkog skladiÅ¡ta

`InMemoryCourseStoreReader` implementira `ICourseReader` nad istim `InMemoryCourseStore` u koje upisuju kreiranje i izmena predmeta, pa se novokreiran predmet odmah vidi u pretrazi i prikazu. Pristup skladiÅ¡tu je pod zakljuÄavanjem (`SyncRoot`), a Äitanje vraÄ‡a kopiju liste. Pri pokretanju se skladiÅ¡te puni demo predmetima ERS i OIB (`DemoData.CreateCourseStore()`), jer ih po istim identifikatorima koriste i druge celine.

### OgraniÄenja

- Podaci su samo u memoriji i gube se pri ponovnom pokretanju.
- Pretraga i prikaz (`GET`) joÅ¡ nisu zaÅ¡tiÄ‡eni prijavom; zaÅ¡tita zavisi od integracije ST-002.
- Pretraga ne obuhvata opis predmeta, samo oznaku i naziv.

### Testiranje

Dodati su automatski testovi koji proveravaju:

- pretragu po oznaci i delu naziva, bez obzira na veliÄinu slova, uz trimovanje i sortiranje po oznaci
- ceo katalog za prazan upit, praznu listu kao uspeh i granicu duÅ¾ine upita (100 prihvaÄ‡eno, 101 odbijeno bez poziva izvora)
- prikaz predmeta, nepoznat identifikator, deaktiviran predmet i `Guid.Empty`
- pad izvora (`CoursesUnavailable`) i otkazivanje zahteva (`RequestCancelled`), kao i razliku izmeÄ‘u otkazivanja i otkazanog tokena
- Äitanje iz zajedniÄkog skladiÅ¡ta, ukljuÄujuÄ‡i da pretraga nalazi predmet kreiran posle pokretanja

Testovi: `tests/Tests/Application/SearchCoursesHandlerTests.cs`, `tests/Tests/Application/GetCourseHandlerTests.cs`, `tests/Tests/Infrastructure/InMemoryCourseStoreReaderTests.cs`.

### RuÄna provera

Pokreni API i u drugom terminalu proveri odgovore:

```powershell
dotnet run --project src/Api --configuration Release -- --urls http://127.0.0.1:5098
```

```powershell
curl.exe -i "http://127.0.0.1:5098/courses"
curl.exe -i "http://127.0.0.1:5098/courses?query=ers"
curl.exe -i "http://127.0.0.1:5098/courses/11111111-1111-1111-1111-111111111111"
curl.exe -i "http://127.0.0.1:5098/courses/00000000-0000-0000-0000-000000000001"
```

Prva tri odgovora su 200, a poslednji je 404 sa Å¡ifrom `CourseNotFound`. Za 400 poÅ¡alji upit duÅ¾i od 100 znakova.

### DelimiÄna ST-001 implementacija (KorisniÄki nalozi)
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

U okviru prvog sprinta, implementiran je deo funkcionalnosti **ST-001 (KorisniÄki nalozi)**. Implementacija striktno prati obrazac `Command â†’ Handler â†’ Repository â†’ Domain` i ne naruÅ¡ava arhitektonske granice izmeÄ‘u slojeva.

**Å ta je trenutno implementirano:**
*   **Kreiranje korisnika:** Implementiran je `CreateUserHandler` u `Application` sloju, koji omoguÄ‡ava kreiranje naloga sa imenom, prezimenom, korisniÄkim imenom i ulogom.
*   **Normalizacija i validacija:** KorisniÄko ime se automatski normalizuje (trim + mala slova). Sistem odbija kreiranje naloga sa praznim obaveznim poljima (ime, prezime, korisniÄko ime) bacanjem `ArgumentException`.
*   **Provera duplikata:** OnemoguÄ‡eno je kreiranje naloga ako korisniÄko ime veÄ‡ postoji (provera je case-insensitive). U sluÄaju duplikata baca se `InvalidOperationException`.
*   **Email adresa:** OmoguÄ‡en je opcioni unos i validacija email adrese, Äija je logika izdvojena u `User.Email.cs` (partial klasa).
*   **Automatski testovi:** Dodati su testovi (`CreateUserHandlerTests`) koji pokrivaju uspeÅ¡ne scenarije, nevalidne unose, odbijanje duplikata, kao i test za paralelno kreiranje (thread-safety) koji osigurava da se u istom trenutku ne moÅ¾e kreirati viÅ¡e naloga sa istim korisniÄkim imenom.

**OgraniÄenje:** Autentifikacija, autorizacija, Äuvanje u trajnoj bazi, kao i potpuna aktivacija naloga (slanje tokena, postavljanje lozinke) nisu deo ove faze. Endpoint za kreiranje korisnika nije izloÅ¾en na API nivou, veÄ‡ je implementiran iskljuÄivo na nivou aplikacionog sloja (Application).
## Kreiranje i Äuvanje predmeta (ST-003, tim 9)

Implementirana je funkcionalnost kreiranja novih predmeta i njihovog Äuvanja u zajedniÄkom memorijskom skladiÅ¡tu, u skladu sa zahtevom ST-003. Funkcionalnost omoguÄ‡ava kreiranje predmeta sa oznakom, nazivom i opisom, uz proveru ispravnosti podataka i jedinstvenosti oznake.

### Kreiranje predmeta

Kreiranje predmeta realizovano je kroz aplikacioni sluÄaj upotrebe koji obuhvata:

- `CreateCourseCommand` â€“ ulazni objekat koji sadrÅ¾i oznaku (`Code`), naziv (`Name`) i opis (`Description`) predmeta.
- `CreateCourseHandler` â€“ obraÄ‘uje zahtev za kreiranje predmeta, formira novi domenski entitet `Course`, proverava da li oznaka veÄ‡ postoji i prosleÄ‘uje predmet repozitorijumu radi Äuvanja.
- `ICourseCreationRepository` â€“ interfejs koji definiÅ¡e operacije provere postojanja predmeta prema oznaci i dodavanja novog predmeta.

Domenski entitet `Course` proÅ¡iren je atributima `Description` i `IsActive`, kao i konstruktorom koji omoguÄ‡ava inicijalizaciju predmeta sa opisom. Prilikom kreiranja, oznaka se normalizuje uklanjanjem suviÅ¡nih razmaka i pretvaranjem slova u velika, dok se naziv i opis oslobaÄ‘aju suviÅ¡nih razmaka.

Prilikom kreiranja proverava se da li su oznaka i naziv ispravni i da li veÄ‡ postoji predmet sa istom oznakom. Kreiranje se odbija ukoliko podaci nisu ispravni ili je oznaka veÄ‡ zauzeta.

### ÄŒuvanje predmeta

Za Äuvanje predmeta implementirano je privremeno memorijsko skladiÅ¡te:

- `InMemoryCourseStore` â€“ zajedniÄko skladiÅ¡te predmeta zasnovano na strukturi `Dictionary<Guid, Course>`, gde se predmeti identifikuju pomoÄ‡u jedinstvenog identifikatora.
- `InMemoryCourseCreationRepository` â€“ implementacija interfejsa `ICourseCreationRepository`, zaduÅ¾ena za proveru postojanja i dodavanje predmeta u skladiÅ¡te.

SkladiÅ¡te je registrovano kao **Singleton** putem Dependency Injection mehanizma, Äime se obezbeÄ‘uje da razliÄite instance repozitorijuma koriste iste podatke tokom rada aplikacije. Pristup zajedniÄkom skladiÅ¡tu zaÅ¡tiÄ‡en je mehanizmom zakljuÄavanja radi oÄuvanja konzistentnosti podataka pri konkurentnim operacijama.

### OgraniÄenja implementacije

Trenutna implementacija koristi iskljuÄivo memorijsko skladiÅ¡tenje. Podaci o kreiranim predmetima dostupni su tokom rada aplikacije, ali se gube nakon njenog ponovnog pokretanja. Trajno Äuvanje podataka u bazi biÄ‡e implementirano nakon uspostavljanja baze podataka na nivou projekta.

### Testiranje

Dodati su automatski testovi koji proveravaju:

- UspeÅ¡no kreiranje predmeta sa ispravnim podacima.
- Odbijanje kreiranja predmeta sa veÄ‡ postojeÄ‡om oznakom.
- Odbijanje neispravne oznake ili praznog naziva.
- Normalizaciju oznake predmeta.
- UspeÅ¡no Äuvanje predmeta u memorijskom skladiÅ¡tu.
- Odbijanje dupliranih oznaka i identifikatora.
- Deljenje podataka izmeÄ‘u razliÄitih instanci repozitorijuma koje koriste isto skladiÅ¡te.
- Ispravno ponaÅ¡anje pri otkazivanju operacija.

### Izmena predmeta (ST-003)

Administrator moÅ¾e da izmeni podatke postojeÄ‡eg predmeta preko endpointa `PUT /courses/{id}`.

Izmena obuhvata naziv, opis i oznaku predmeta. Promena oznake dozvoljena je samo kada ne postoji aktivno izvoÄ‘enje predmeta, dok izmena naziva i opisa ostaje dozvoljena.

Obrada zahteva realizovana je kroz `UpdateCourseHandler` u Application sloju, dok `InMemoryCourseManagementRepository` u Infrastructure sloju koristi postojeÄ‡e zajedniÄko memorijsko skladiÅ¡te `InMemoryCourseStore`.

Za pristup funkcionalnosti proveravaju se administratorska ovlaÅ¡Ä‡enja.

**Obrada greÅ¡aka**

Za izmenu predmeta uveden je zaseban `CourseUpdateErrorResults` mapper, koji se koristi iskljuÄivo za PUT operaciju. PostojeÄ‡i GET endpointi za pretragu i prikaz predmeta nastavljaju da koriste `CourseErrorResults`, Äime je saÄuvano postojeÄ‡e mapiranje greÅ¡aka.

Mapiranje greÅ¡aka prilikom izmene predmeta:
- `CourseNotFound` â€“ 404 Not Found
- `DuplicateCourseCode` â€“ 409 Conflict
- `CourseCodeLocked` â€“ 409 Conflict
- `InvalidCourseData` â€“ 400 Bad Request
- `CoursesUnavailable` â€“ 500 Internal Server Error
- `RequestCancelled` â€“ 499 (postojeÄ‡a projektna konvencija)

**ÄŒuvanje podataka**

Podaci se trenutno Äuvaju u memoriji koriÅ¡Ä‡enjem zajedniÄkog skladiÅ¡ta `InMemoryCourseStore`. Ovo predstavlja privremeno reÅ¡enje, jer baza podataka na nivou projekta joÅ¡ uvek nije uspostavljena. Prelazak na trajno Äuvanje podataka biÄ‡e implementiran nakon uspostavljanja baze podataka.

**Testiranje**

Dodati su aplikacioni, infrastrukturni i API testovi:
- `tests/Tests/Application/UpdateCourseHandlerTests.cs`
- `tests/Tests/Infrastructure/InMemoryCourseManagementRepositoryTests.cs`
- `tests/Tests/Api/CourseErrorResultsMappingTests.cs`

API testovi proveravaju ispravnost mapiranja greÅ¡aka postojeÄ‡ih GET operacija i nove PUT operacije na odgovarajuÄ‡e HTTP status kodove.

### IzvoÄ‘enja studenta (ST-007, US-7.1 tim 2)

Prijavljeni student dobija listu izvoÄ‘enja na koja je aktivno upisan (naziv predmeta i akademska godina) preko zaÅ¡tiÄ‡enog `GET /api/student/izvodjenja`. ID studenta se uzima iskljuÄivo iz sesije (US-7.5), nikad iz zahtjeva. Prekinuto Älanstvo se ne briÅ¡e, veÄ‡ dobija status `Terminated` i ne prikazuje se, pa istorija ostaje saÄuvana. Isto izvoÄ‘enje se vraÄ‡a samo jednom, sortirano po akademskoj godini pa po nazivu. OÄekivani neuspjeh se ne prijavljuje izuzetkom ni `null` vrijednoÅ¡Ä‡u: sluÄaj upotrebe vraÄ‡a `Result` sa kodom (`StudentRequired` â†’ 401, `RequestCancelled` â†’ 499). Kod: `src/Domain/Offerings`, `src/Domain/Enrollments`, `src/Domain/Common`, `src/Application/Enrollments`, `src/Infrastructure/Enrollments`. Testovi: `tests/Tests/Domain/Enrollments`, `tests/Tests/Domain/Common`, `tests/Tests/Application/Enrollments`, `tests/Tests/Infrastructure/Enrollments`, `tests/Tests/Architecture/StudentOfferingsConventionsTests.cs`.

### PoÄetna strana sa karticama predmeta (ST-007, US-7.7 tim 2)

`GET /` otvara poÄetnu stranu (`src/Api/wwwroot`). Student posle unosa tokena sesije vidi kartice svojih predmeta (naziv i akademska godina) iz zaÅ¡tiÄ‡enog `GET /pocetna`. U Development okruÅ¾enju API pri pokretanju ispisuje demo token studenta. Detalji, dijagram toka i testovi: [docs/2/us-7.7-kartice-izvodjenja.md](docs/2/us-7.7-kartice-izvodjenja.md), odluka: [ADR-0004](docs/adr/0004-web-prikaz-pocetne-strane.md).

### Otvorene aktivnosti i bedÅ¾ (ST-007, US-7.3 i US-7.9 tim 2)

Za svako izvoÄ‘enje na koje je student upisan sistem broji otvorene aktivnosti (objavljene, podrÅ¾ane u registru US-7.6, sa rokom u buduÄ‡nosti i bez vaÅ¾eÄ‡e predaje) i prikazuje ih kao bedÅ¾ na kartici; kada je broj 0, bedÅ¾a nema. PojedinaÄni produÅ¾en rok studenta (ST-015) vaÅ¾i umesto zajedniÄkog. Pravilo postoji na jednom mestu (`OpenActivityRule`), broj se ne keÅ¡ira, a oÄekivani neuspeh se vraÄ‡a kao `Result` sa kodom, bez izuzetaka i `null` vrednosti. Kod: `src/Domain/Activities`, `src/Application/Activities`, `src/Infrastructure/Activities`, bedÅ¾ u `src/Api/wwwroot/js/offering-card.js`. Detalji, dijagram toka i testovi: [docs/2/us-7.3-7.9-otvorene-aktivnosti.md](docs/2/us-7.3-7.9-otvorene-aktivnosti.md).

### Registar podrÅ¾anih funkcija (ST-007, US-7.6 tim 2)

Sistem vodi listu podrÅ¾anih vrsta aktivnosti (obaveÅ¡tenje, materijal, zadatak) i funkcionalnih oblasti, kako poÄetni pregled ne bi prikazivao veze ka funkcijama koje ne rade. Lista je u `src/Infrastructure/Dashboard/SupportedFeatures.cs`, a pravila u `src/Domain/Dashboard/FeatureRegistry.cs`. NepodrÅ¾ana vrsta aktivnosti se ne broji u otvorenim aktivnostima (US-7.3) i nema vezu na poÄetnoj strani (US-7.4, US-7.10). `GET /features` vraÄ‡a podrÅ¾ane vrste i oblasti, a `GET /features/activity-types/{vrsta}` proverava da li je vrsta podrÅ¾ana; isti spisak ispisuje i konzolna aplikacija (`dotnet run --project src/ConsoleUi -- st-007`). Testovi: `tests/Tests/Domain/Dashboard`, `tests/Tests/Application/Dashboard`, `tests/Tests/Infrastructure/Dashboard`.

### Servis poÄetnog pregleda (ST-007, US-7.4 tim 2)

Jedan servis, `GetHomeOverviewHandler`, sastavlja ceo poÄetni pregled iz izvornih evidencija: izvoÄ‘enja iz US-7.1 i US-7.2, broj otvorenih aktivnosti iz US-7.3 i veze prema registru podrÅ¾anih funkcija (US-7.6). Servis nema keÅ¡ ni sopstvene kopije Älanstva, rokova i stanja, pa svaki zahtev ponovo Äita izvore. ZaÅ¡tiÄ‡eni `GET /pocetna` vraÄ‡a JSON sa listama `teaching` (â€žPredajemâ€) i `enrolled` (â€žUpisan samâ€); bez vaÅ¾eÄ‡e sesije vraÄ‡a 401. Kod: `src/Application/Home`, endpoint u `src/Api/Home/HomeEndpoints.cs`. Testovi: `tests/Tests/Application/Home/GetHomeOverviewHandlerTests.cs` (spajanje US-7.1â€“7.3, isto izvoÄ‘enje samo jednom, drugi poziv ponovo Äita izvor, prazan pregled, prazan ID).

### Identitet iz sesije (ST-007, US-7.5 tim 2)

PoÄetni pregled vidi samo prijavljen, aktivan nalog. Iz zahteva se Äita iskljuÄivo token iz zaglavlja `Authorization: Bearer â€¦`; ID korisnika daje sesija, nikad query, ruta ili telo zahteva. Bez vaÅ¾eÄ‡e sesije ili sa deaktiviranim nalogom svi endpointi poÄetnog pregleda vraÄ‡aju 401, i to veÄ‡ pri sledeÄ‡em zahtevu, jer se stanje naloga proverava pri svakom zahtevu. OÄekivani neuspeh se ne prijavljuje izuzetkom ni `null` vrednoÅ¡Ä‡u: `ResolveSessionUserHandler` vraÄ‡a `Result` sa kodom (`TokenRequired`, `SessionNotFound`, `AccountInactive`). Sesije i stanje naloga su privremeno u memoriji dok se ne integriÅ¡u ST-001 i ST-002. Kod: `src/Application/Identity`, `src/Infrastructure/Identity`, `src/Api/Identity`. Testovi: `tests/Tests/Application/Identity`, `tests/Tests/Infrastructure/Identity`, `tests/Tests/Api/SessionIdentityEndpointTests.cs` (deaktiviran nalog dobija 401 pri sledeÄ‡em zahtevu) i `tests/Tests/Architecture/SessionIdentityConventionsTests.cs`.

### Veze ka sadrÅ¾aju i obavezama (ST-007, US-7.10 tim 2)

Kartica na poÄetnoj strani ima vezu ka stranici izvoÄ‘enja, ka podrÅ¾anim delovima predmeta i ka svakom otvorenom zadatku (`openTasks` u `GET /pocetna`). Å ta je otvoreno odluÄuje isto pravilo kao bedÅ¾ (US-7.3, US-7.9), a vezu pravi registar (US-7.6), pa nacrt i nepodrÅ¾ane funkcije nemaju vezu. OvlaÅ¡Ä‡enje se proverava i pri otvaranju veze, ne samo pri prikazu: `GET /offerings/{id}`, `/offerings/{id}/{deo}` i `/offerings/{id}/assignments/{zadatakId}` vraÄ‡aju 404 za tuÄ‘ predmet i za nacrt koji otvara student, a 401 bez sesije. Kod: `src/Application/Home` (`OpenTaskLinkReader`, `CheckContentAccessHandler`), `src/Api/Home/HomeEndpoints.cs` i `src/Api/wwwroot/js/offering-links.js`. Testovi: `tests/Tests/Application/Home` (`OpenTaskLinkReaderTests`, `HomeOverviewOpenTaskLinksTests`, `CheckContentAccessHandlerTests`), `tests/Tests/Api/ContentLinkEndpointTests.cs` i `tests/Web/offering-links.test.mjs`. RuÄna provera: u Development okruÅ¾enju ERS ima jedan objavljen zadatak i jedan nacrt; demo student vidi vezu samo ka objavljenom, a klik na vezu ispisuje Å¡ta je otvoreno.

### UÄitavanje, prazno stanje i greÅ¡ka (ST-007, US-7.11 tim 2)

PoÄetna strana jasno razlikuje tri stanja: dok odgovor stiÅ¾e prikazuje â€žUÄitavanje predmetaâ€¦â€, korisnik bez izvoÄ‘enja dobija poruku da nema nijedan predmet, a kada server nije dostupan prikazuje se greÅ¡ka sa dugmetom â€žPokuÅ¡aj ponovoâ€. Istekla sesija (401) briÅ¡e token i traÅ¾i novu prijavu. Vreme poslednjeg uÄitavanja prikazuje se u formatu dd.MM.yyyy. HH:mm u lokalnoj zoni pregledaÄa. Kod ne baca izuzetke i ne vraÄ‡a `null`: nepoznato stanje vraÄ‡a `false`, a neispravan datum prazan tekst. `GET /pocetna` Å¡alje `Cache-Control: no-store`, pa se ne prikazuju stari podaci. Kod: `src/Api/wwwroot/js/home-status.js`, `home-page.js` i `date-format.js`. Testovi: `tests/Web/home-status.test.mjs`, `home-page.test.mjs` (test za svako od tri stanja), `date-format.test.mjs` i `tests/Tests/Api/HomeStatesPageTests.cs`. Pokretanje JS testova:

    node --test "tests/Web/*.test.mjs"

RuÄna provera: u alatima pregledaÄa (F12 â†’ Network) ukljuÄiti **Offline** posle uÄitavanja i ponovo uneti token; pojavljuje se greÅ¡ka sa dugmetom, a posle vraÄ‡anja na **No throttling** dugme ponovo uÄitava kartice.

### Testovi prihvatanja poÄetnog pregleda (ST-007, US-7.12 tim 2)

Automatski testovi prihvatanja (`tests/Tests/Acceptance`) proveravaju ceo poÄetni pregled nad pravim komponentama US-7.1â€“7.10 i kroz zaÅ¡tiÄ‡eni `GET /pocetna`: student iz dva predmeta sa jednim otvorenim zadatkom vidi oba predmeta i vezu ka zadatku, promena roka se vidi veÄ‡ pri sledeÄ‡em zahtevu, odgovor se ne keÅ¡ira i meri se vreme odgovora za korisnika sa 10 izvoÄ‘enja. Podaci u testovima su sintetiÄki. Pokretanje samo testova prihvatanja:

    dotnet test Solution.sln --filter "TestCategory=Acceptance" --logger "console;verbosity=detailed"

Rezultati izvrÅ¡avanja i merenja: [docs/2/us-7.12-testovi-prihvatanja.md](docs/2/us-7.12-testovi-prihvatanja.md).

## ST-001: Korisnički nalozi

**Dodeljivanje uloga i skladiÅ¡tenje korisniÄkih podataka (sprint 1).** Korisnik (`User`) ima jednu od uloga `Administrator`, `Nastavnik`, `Asistent` ili `Student` (`UserRole`), a uloga se zadaje pri kreiranju kroz `CreateUserCommand`. Podaci se validiraju u domenu, a korisniÄko ime se normalizuje (trim i mala slova). ÄŒuvanje ide kroz port `IUserRepository`, a memorijska implementacija `InMemoryUserRepository` pod `lock`-om garantuje jedinstvenost ID-a i korisniÄkog imena. Radnje koje sme samo administrator proverava `AdministratorGuard`.

**Aktivacija naloga (sprint 2).** Nalog se aktivira jedinstvenim kodom: administrator izdaje kod, korisnik njime aktivira nalog.

- Kod je nasumiÄan (32 bajta), vaÅ¾i 24 sata i moÅ¾e se iskoristiti samo jednom.
- Novi kod za istog korisnika poniÅ¡tava prethodni.
- Izdavanje koda je dozvoljeno samo administratoru, a aktivacija je javna jer je sam kod dokaz.

| Ruta | Ko sme | Odgovori |
| --- | --- | --- |
| `POST /users/{userId}/activation-code` | administrator | 201, 401, 403, 404, 409 |
| `POST /users/activate` | svako ko ima kod | 200, 400, 404, 409 |

**Gde je kod:** `Domain/Users` (`User`, `UserRole`, `ActivationCode`), `Application/Users` (`IUserRepository`, `AdministratorGuard`, `IssueActivationCodeHandler`, `ActivateWithCodeHandler`), `Infrastructure/Users` (`InMemoryUserRepository`, `InMemoryActivationCodeRepository`, `DemoUsers`), `Api/Users` (`ActivationEndpoints`).

**Testovi:** `dotnet test Solution.sln` pokreÄ‡e testove za `User`, `InMemoryUserRepository` (ukljuÄujuÄ‡i paralelno dodavanje), `AdministratorGuard` i aktivaciju (vaÅ¾eÄ‡i, istekao i iskoriÅ¡Ä‡en kod, zamena koda, ovlaÅ¡Ä‡enja).

**OgraniÄenja:**
- Podaci i kodovi se Äuvaju u memoriji i nestaju kad se aplikacija ugasi.
- Kod se vraÄ‡a administratoru u odgovoru, jer slanje mejlom nije deo ovog zadatka.
- Identitet aktera dolazi iz demo prijave (`X-Demo-UserId`, samo u Development okruÅ¾enju), Å¡to nije prava autentifikacija.
- HTTP testovi za rute aktivacije nisu dodati.

### Upravljanje rokovima i meseÄni kalendar (ST-015 i ST-016 â€” tim 10)

Implementirani su zahtevi za pregled i produÅ¾enje rokova (**ST-015**) i meseÄni pregled kalendara obaveza (**ST-016**):

- `GET /api/StudentRokovi/zadaci/{zadatakId}/studenti/{studentId}/primenljivi-rok` â€” vraÄ‡a vaÅ¾eÄ‡i rok za studenta (pojedinaÄni produÅ¾eni rok ako postoji, inaÄe osnovni rok zadatka).
- `PUT /api/nastavnik/rokovi/pojedinacni` â€” produÅ¾ava pojedinaÄni rok studentu; zahteva autentifikaciju (`[Authorize]`), ulogu `Nastavnik` iz serverskih claim-ova i proveru prava nastavnika nad konkretnim zadatkom (`401`/`403`/`200`).
- `GET /api/calendar?godina=2026&mesec=11` â€” vraÄ‡a meseÄni raspored aktivnosti za prijavljenog korisnika (identitet se preuzima iz serverskih claim-ova).

**Napomena:** Trenutna infrastruktura koristi memorijske/testne repozitorijume (`FailClosedRokoviRepository` i `MockCalendarReadRepository`) dok se ne poveÅ¾e trajna baza podataka. Arhitekturni dijagram i DFD nalaze se u folderu `docs/`.

### ST-015 – Produženje rokova i provera zakasnelih predaja (grana tima 10)

Implementirana je domenska i aplikaciona logika za hijerarhiju primenljivih rokova i evaluaciju vremena predaje zadatka, zajedno sa zaštićenim HTTP rutama i automatskim testovima:

- **Hijerarhija primenljivog redovnog roka:** `RokDorade` (važi isključivo kada je `jeDorada=true`) → `PojedinacniRok` studenta → `ZajednickiRok` zadatka.
- **Evaluacija predaje i kašnjenja:** Za prosleđeno stvarno vreme predaje određuje se da li je predaja blagovremena (`Kasnjenje = 0`), prihvaćena sa zakašnjenjem (kada je na zadatku dozvoljeno kašnjenje do `DodatniDatumZaKasnjenje`, uz računanje tačnog kašnjenja u odnosu na primenljivi redovni rok) ili odbijena.
- **API rute (`StudentRokoviController`, zahtevaju autentifikaciju i proveru prava nad zadatkom/studentom):**
  - `GET /api/StudentRokovi/zadatci/{zadatakId}/studenti/{studentId}/primenljivi-rok?jeDorada=false`
  - `GET /api/StudentRokovi/zadatci/{zadatakId}/studenti/{studentId}/provera-predaje?vremePredaje={ISO8601}&jeDorada=false`
- **Testovi:** Pokreću se komandom `dotnet test Solution.sln` (unit testovi za `GetPrimenljiviRokQueryHandler` i `ProveriPredajuRokaQueryHandler`, kao i HTTP integracioni testovi za `StudentRokoviController`).

**Trenutni status integracije:** Upiti, kontroler i testovi su kompletni; trajna perzistencija u `Infrastructure` sloju (zamena `FailClosedRokoviRepository`) i nastavničke komande za izmenu rokova dopunjuju se u okviru iste grane `tim10---ST-015`.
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
git clone [https://github.com/owlCoder/studium.git](https://github.com/owlCoder/studium.git)
cd studium
dotnet restore Solution.sln
dotnet build Solution.sln --configuration Release
dotnet test Solution.sln --configuration Release
dotnet run --project src/ConsoleUi
dotnet run --project src/Api
```

Poslednje dve komande pokreÄ‡u alternativne ulaze; nisu potrebne istovremeno. API ispisuje adresu u terminalu. Proveriti `GET /health` i demonstracioni `GET /demo/courses`.

## KT1 scenario (ST-031 i ST-032)

```bash
dotnet run --project src/ConsoleUi -- st-031-032
```

Komanda pokreÄ‡e scenario kontrolne taÄke: odbijen termin koji se zavrÅ¡ava pre poÄetka, kreiranje termina, oznaÄavanje kao OdrÅ¾an, spisak podobnih studenata, unos prisustva i prikaz da student bez unosa ostaje `Neevidentirano` (ne `Odsutan`), kao i odbijanje unosa na otkazan termin.

Pokretanje i provera ST-031 i ST-032 kroz HTTP API (demo tokeni, skripta sa 12 koraka za Windows, macOS i Linux): [docs/st-031-032/pokretanje.md](docs/st-031-032/pokretanje.md).

### Provera oba scenarija

1. `dotnet run --project src/ConsoleUi` â†’ prva linija je `STUDIUM | Demonstracija Äitanja kataloga (nije ST-003)` i ispisuje listu predmeta.
2. `dotnet run --project src/ConsoleUi -- st-031-032` â†’ prva linija je `STUDIUM | KT1 scenario (ST-031 + ST-032)`, a u koraku 6 Marko ima stanje `Neevidentirano`.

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

1. Unesi prikazani ID izvoÄ‘enja ERS. Opcijama `1`â€“`4` unesi naziv `DomaÄ‡i zadatak`, opis, uputstvo i rok `15.01.2027 18:30 +01:00`.
2. Ponovo izaberi `1` i promeni naziv u `DomaÄ‡i zadatak 1`. Proveri da se izmenjeni naziv i ostale vrednosti vide u formi.
3. Izaberi `5` za Äuvanje. Konzola ispisuje `Nacrt je saÄuvan. ID zadatka:` i identifikator koji je vratio API.
4. Ponovo pokreni konzolnu formu, izaberi prikazani ID izvoÄ‘enja OIB, unesi naziv i potvrdi opcijom `5`. Demo nastavnik je angaÅ¾ovan na ERS-u, pa za OIB API vraÄ‡a `403 Forbidden`, a konzola prikazuje poruku o nedozvoljenom pristupu.

Za proveru greÅ¡aka probaj da potvrdiÅ¡ prazan naziv ili da posle vaÅ¾eÄ‡eg roka uneseÅ¡ `31.02.2027 18:30 +01:00`. Forma ostaje otvorena i moÅ¾eÅ¡ da nastaviÅ¡ unos. Opcija `0` prekida unos bez slanja zahteva.

Scenario koristi demo prijavu i memorijsko Äuvanje. Nacrti se gube kad se API zaustavi. [Dijagrami arhitekture i toka podataka za US-01](docs/tim14/st-011-us-01-kt2.md)

## Kako nastaviti

1. ProÄitati [specifikaciju i mapiranje zahteva](docs/requirements/README.md) i odabrati dodeljeni zahtev ST-xxx.
2. Opisati poslovna pravila i kriterijume prihvatanja pre pisanja implementacije.
3. Odrediti granice: model u `Domain`, orkestracija u `Application`, implementacija zavisnosti u `Infrastructure`, ulaz u `Api` ili `ConsoleUi`.
4. Dodati testove za uspeÅ¡ne, graniÄne i odbijene ishode; proveriti prava pristupa na nivou zapisa.
5. Raditi na grani `feature/<st-oznaka>-<opis>` i otvoriti Pull Request.
6. Za bitne projektantske odluke koristiti [ADR Å¡ablon](docs/templates/adr.md).

**Bezbednost:** poÄetni Å¡ablon ne sadrÅ¾i autentifikaciju, trajnu bazu niti produkcionu konfiguraciju. Ne izlagati ga internetu kao gotovu aplikaciju. Ne koristiti demonstracione vrednosti kao produkcione kredencijale.

## Dokumentacija

- [Uputstvo za doprinos](CONTRIBUTING.md)
- [Arhitektonske granice](docs/architecture.md)
- [ST-001â€“ST-100: indeks svih zahteva](docs/requirements/ST-INDEX.md)
- [PraÄ‡enje zahteva i kriterijumi prihvatanja](docs/requirements/README.md)
- [VodiÄ za prvi doprinos](docs/first-contribution.md)
- [Smernice za model podataka](docs/data-model-guidelines.md)
- [Predlog razvojnog toka prema oblastima ERS](docs/learning-path.md)
- [Pravila za AI agente](AGENTS.md)
- [ADR Å¡ablon](docs/templates/adr.md)

Materijali predmeta i detaljna projektna specifikacija predstavljaju izvor poslovnih zahteva; primeri u repozitorijumu sluÅ¾e iskljuÄivo za poÄetnu organizaciju koda.

### Dijagram arhitekture sistema (ST-016)
![Arhitektura sistema ST-016](docs/DijagramArhitekture-ST-016.png)

### Dijagram toka podataka (ST-016)
![Dijagram toka podataka ST-016](docs/DijagramTokaPodataka-ST-016.png)

### Ponovljivo pokretanje i demonstracija (ST-016)
```bash
dotnet build
dotnet test
dotnet run --project src/ConsoleUi

## Pokretanje

1. Kloniraj repozitorijum i otvori solution u Visual Studiju.
2. Instaliraj .NET 8 SDK (`dotnet --list-sdks` treba da prikaÅ¾e liniju koja poÄinje sa `8.0.`).
3. Desni klik na projekat `ConsoleUi`, pa **Set as Startup Project**.
4. Pokreni sa **Ctrl+F5**.

OÄekivani ispis polaznog demoa: naslov "STUDIUM | Demonstracija Äitanja kataloga"
i spisak predmeta (ERS, OIB). Program se zavrÅ¡ava sa kodom 0.

Testovi: **Test â†’ Run All Tests** (NUnit, projekat `Tests`).

## Struktura rjeÅ¡enja

| Projekat | Uloga |
|---|---|
| `Domain` | Entiteti i pravila koja vaÅ¾e uvijek (validacija u konstruktoru) |
| `Application` | Servisi i interfejsi, provjera ovlaÅ¡Ä‡enja |
| `Infrastructure` | Repozitorijumi i Äuvanje podataka |
| `ConsoleUi` | IzvrÅ¡ni projekat, konzolni meniji |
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

Akademske godine i izvoÄ‘enja predmeta (ST-004), te nastavnici i saradnici na
predmetu (ST-005).Plan, pravila i zavisnosti: [plan](docs/tim5/plan.md).
Dijagrami: [arhitektura](docs/tim5/dijagram-arhitekture.drawio.png), [tok podataka](docs/tim5/dijagram-toka-podataka.drawio.png).

## ST-004: akademske godine i izvoÄ‘enja predmeta (tim 5)

DelimiÄna in-memory implementacija. Nije kompletan ST-004 (videti *OgraniÄenja*).

### Pokretanje ST-004 demoa

```bash
dotnet run --project src/ConsoleUi -- --demo-st004  # godina, izvoÄ‘enje i odbijeni pokuÅ¡aji
dotnet run --project src/ConsoleUi -- --demo-godine # akademske godine
dotnet run --project src/ConsoleUi -- --sve         # oba scenarija
dotnet run --project src/ConsoleUi -- --tok         # ceo tok: godina â†’ izvoÄ‘enje â†’ odgovorni â†’ saradnici
```

`--demo-godine` ispisuje korake 1â€“7; odbijeni unosi se prikazuju kao `ODBIJENO - ...`, a neoÄekivan ishod kao `[GRESKA DEMOA]`.

U Visual Studio-u: desni klik na `ConsoleUi` â†’ *Properties* â†’ *Debug* â†’ *Command line arguments* (npr. `--demo-st004`).

### UraÄ‘eno

**KT1**
- Domain: `AcademicYear`, `CourseOffering`, `OfferingState`
- Application: kreiranje, pregled, pretraga i izmena akademskih godina; kreiranje izvoÄ‘enja
- Infrastructure: `InMemoryAcademicYearRepository`, `InMemoryCourseOfferingRepository` (atomarno dodavanje uz `lock`)
- Dijagrami arhitekture i toka podataka

**KT2**
- Povezivanje sa ST-002: otvaranje i izmenu akademske godine, otvaranje izvoÄ‘enja, promenu stanja i arhiviranje izvoÄ‘enja mogu da urade samo administratori (`UserContext`, `UserRole`, polje `RequestedBy` u komandama)
- Svi handleri vraÄ‡aju `Result` ([ADR-0006](docs/adr/0006-result-umesto-izuzetaka.md)), bez izuzetaka; odbijena operacija ne menja saÄuvane podatke
- Povezivanje sa ST-003: `InMemoryCourseOfferingRepository` implementira `ICourseOfferingLookup`
- Povezivanje sa ST-006: novi interfejs `IOfferingStateReader` (postojanje i stanje izvoÄ‘enja)
- ConsoleUi: ST-004 demo se bira argumentom; greÅ¡ke se prikazuju iz `Result`-a, bez try/catch
- Promena stanja i arhiviranje izvoÄ‘enja (`ChangeOfferingStateHandler`, `ArchiveCourseOfferingHandler`), samo administrator
- Testovi: `IntegrationContractsTests`, `OfferingAuthorizationTests`, `AcademicYearsRulesTests`, `AcademicYearsAuthorizationTests`, `OfferingStateRulesTests`, `CourseOfferingArchiveTests`
- AÅ¾urirani dijagram arhitekture i DFD

### Poslovna pravila

- Oznaka akademske godine je obavezna, bez razmaka na krajevima i jedinstvena bez obzira na velika i mala slova.
- PoÄetak godine prethodi zavrÅ¡etku; izmena zadrÅ¾ava isti Id.
- Akademsku godinu mogu da otvore i izmene samo prijavljeni administratori.
- IzvoÄ‘enje je jedinstveno za par (predmet, akademska godina); deaktiviran predmet ne moÅ¾e dobiti novo izvoÄ‘enje.
- IzvoÄ‘enje moÅ¾e otvoriti samo prijavljen administrator.
- Stanja izvoÄ‘enja idu samo unapred: U pripremi â†’ Aktivno â†’ ZavrÅ¡eno; arhivira se samo zavrÅ¡eno izvoÄ‘enje, jednom.
- Odbijena operacija ne menja prethodno vaÅ¾eÄ‡e stanje.

### Integracija sa drugim delovima

| Deo | Smer | Interfejs | Status |
| --- | --- | --- | --- |
| ST-002 prijava i uloge | ST-004 koristi | `UserContext`, `UserRole` | povezano |
| ST-003 katalog predmeta | ST-004 koristi | `ICourseReader` (postojanje i `IsActive` predmeta) | povezano |
| ST-003 katalog predmeta | ST-003 koristi ST-004 | `ICourseOfferingLookup` (ima li aktivnih izvoÄ‘enja) | povezano |
| ST-006 upis studenata | ST-006 koristi ST-004 | `IOfferingStateReader` (stanje izvoÄ‘enja) | povezano |
| ST-005 nastavnici | ST-005 koristi ST-004 | `CourseOffering.Id` | u toku |

### OgraniÄenja

- Pregled izvoÄ‘enja (P4) je planiran, joÅ¡ nije implementiran.
- Podaci se Äuvaju u SQLite fajlu (videti Trajno Äuvanje); in-memory repozitorijumi ostaju za testove i demo scenarije. Jedinstvenost oznake godine i para (CourseId, AcademicYearId) Äuva sama baza.
- Arhiviranje zavrÅ¡enog izvoÄ‘enja je uraÄ‘eno; poseban zahtev za arhivu (ST-091) nije deo ST-004.

### Trajno Äuvanje (ST-004 i ST-005, tim 5: domen i baza)

Godine, izvoÄ‘enja i angaÅ¾ovanja nastavnika Äuvaju se u SQLite fajlu, pa ostaju i posle ponovnog pokretanja. Kod: `src/Infrastructure/Persistance` (`SqliteStore`, `SqliteAcademicYearRepository`, `SqliteCourseOfferingRepository`, `SqliteTeachingAssignmentRepository`). Isti interfejsi kao in-memory repozitorijumi, pa Domain i Application nisu menjani. OgraniÄenja Äuva baza: UNIQUE oznaka godine, UNIQUE par (CourseId, AcademicYearId), strani kljuÄevi i jedno aktivno angaÅ¾ovanje po korisniku i izvoÄ‘enju. U kodu nema izuzetaka (ADR-0006): `SqliteStore.Create` vraÄ‡a `Result`. ER model: [docs/baza/er-model.md](docs/baza/er-model.md), odluka: [ADR-0007](docs/adr/0007-trajno-cuvanje-sqlite-st-004.md).

Provera da podaci preÅ¾ive restart (pokrenuti dvaput):

    dotnet run --project src/ConsoleUi -- --demo-baza

Prvi put upisuje godinu 2026/2027 i izvoÄ‘enje, drugi put ih Äita iz fajla `data/studium-demo.db` i odbija duplikat. Za novi poÄetak obrisati taj fajl (nije u Git-u). Testovi: `dotnet test Solution.sln --filter "FullyQualifiedName~Persistence"`.

**OgraniÄenje:** Api i postojeÄ‡i scenariji ST-004 i dalje koriste in-memory; SQLite je povezan u `--demo-baza` i testovima. Nema migracija Å¡eme.

### Dijagrami

- IzvoÄ‘enja: [arhitektura](docs/st-004-arhitektura.drawio.png) ([izvor](docs/st-004-arhitektura.drawio)), [tok podataka (DFD)](docs/st-004-dfd.drawio.png) ([izvor](docs/st-004-dfd.drawio))
- Akademske godine: [arhitektura](docs/5/st-004-akademske-godine-arhitektura.png) ([izvor](docs/5/st-004-akademske-godine-arhitektura.drawio)), [tok podataka (DFD)](docs/5/st-004-akademske-godine-dfd.png) ([izvor](docs/5/st-004-akademske-godine-dfd.drawio))
- Rezultati testova (5.12.2026): [snimak ekrana](docs/tim5/st-004-rezultati-testova.png), ukupno 1539, neuspeÅ¡nih 0

### Javni ugovori (Å¡ta ST-004 nudi drugima)

| Ugovor | Ko ga koristi | Å ta vraÄ‡a |
| --- | --- | --- |
| `ICourseOfferingLookup.HasActiveOfferings(courseId)` | ST-003 | da li predmet ima izvoÄ‘enje u stanju Aktivno |
| `IOfferingStateReader.GetStateAsync(offeringId)` | ST-006 | stanje izvoÄ‘enja ili `null` ako ne postoji |
| `CourseOffering.Id` | ST-005, ST-006 | identifikator izvoÄ‘enja |

### Dokumenti

- [ADR-0006: Result umesto izuzetaka](docs/adr/0006-result-umesto-izuzetaka.md)
- [Upotreba AI alata (ST-004 izvoÄ‘enja)](docs/tim5/upotreba-ai-st004.md)
- [Plan tima 5](docs/tim5/plan.md)
- [ST-005: Odgovorni nastavnik (opis, pravila i pokretanje)](docs/tim5/st-005-odgovorni-nastavnik.md)
- [ST-004: IzvoÄ‘enja predmeta (pravila, pokretanje, testovi)](docs/tim5/st-004-izvodjenja.md)


## ST-005: Saradnici na predmetu

### Å ta je uraÄ‘eno
- Domain: `TeachingAssignment`, `Responsibility` (angaÅ¾ovanje se ne briÅ¡e, nego se oznaÄava kao uklonjeno)
- Application: `AddCollaboratorHandler`, `RemoveCollaboratorHandler`, `ListStaffHandler`, `ITeachingStaffQueries`, interfejsi repozitorijuma i korisnika
- Infrastructure: InMemory repozitorijum angaÅ¾ovanja, privremeni `InMemoryUserDirectory`
- Testovi: 24 NUnit testa (uspeÅ¡ni i odbijeni sluÄajevi, konkurentno dodavanje, autorstvo pri uklanjanju, null zahtevi, regresija)

### Poslovni scenario
Odgovorni nastavnik dodaje i uklanja nastavnika ili asistenta na svom izvoÄ‘enju i pregleda spisak saradnika. OvlaÅ¡Ä‡enje se proverava nad konkretnim izvoÄ‘enjem; nalog mora biti aktivan, a uloga naloga mora odgovarati odgovornosti; zavrÅ¡eno ili arhivirano izvoÄ‘enje ne prima izmene; ponovljen zahtev ne pravi duplikat, a korisnik dobija poruku u kojoj ulozi je veÄ‡ angaÅ¾ovan.

Uklanjanje je soft delete: red se Äuva sa `RemovedAt`/`RemovedBy`, pa autorstvo ranijih zapisa ostaje. Odgovornog nastavnika ne uklanja ovaj tok.

GreÅ¡ke se vraÄ‡aju kao zajedniÄki `Result` (`Domain.Common`), bez izuzetaka u poslovnim pravilima. Vreme uklanjanja dobija se spolja (`TimeProvider`).

### KT2, Sprint 1: Å¡ta je uraÄ‘eno
- Uklanjanje saradnika (`RemoveCollaboratorHandler`): soft delete, red se Äuva sa `RemovedAt`/`RemovedBy`, pa autorstvo ranijih zapisa ostaje
- Pravila uklanjanja: samo odgovorni nastavnik tog izvoÄ‘enja uklanja; odgovornog nastavnika ne uklanja ovaj tok; zavrÅ¡eno ili arhivirano izvoÄ‘enje ne prima izmene; ponovo dodavanje uklonjenog saradnika je moguÄ‡e
- ZajedniÄki `Result` umesto izuzetaka: svi handleri vraÄ‡aju `Result` / `Result<T>` sa porukom greÅ¡ke
- AtomiÄno dodavanje: `TryAddAsync` proverava i upisuje pod istim lock-om, pa dva istovremena zahteva ne prave duplikat (pokriveno testom konkurentnosti)
- Vreme spolja: `TimeProvider` umesto sistemskog sata, pa su testovi deterministiÄki
- Ponovno koriÅ¡Ä‡enje postojeÄ‡eg `UserRole` iz `Application.Access` umesto duplikata
- Jasna poruka kad je korisnik veÄ‡ angaÅ¾ovan (navodi se trenutna uloga)
- Testovi: 24 NUnit testa; autorstvo pri uklanjanju je pokriveno posebnim testom
- Ispravke po pregledu PR-a #145 (Markov `TeachingAssignment.cs` vraÄ‡en nepromenjen)

### KT2, Sprint 2: Å¡ta je uraÄ‘eno
- Demo scenario saradnika je u ConsoleUi (`St005Demo`): dodavanje, spisak, odbijeni sluÄajevi i uklanjanje, ukupno 9 koraka.
- Pokretanje: `dotnet run --project src/ConsoleUi -- --demo-st005`
- Poslovne greÅ¡ke se vraÄ‡aju kroz `Result`, bez izuzetaka i bez try/catch.
- Dodata je zaÅ¡tita od `null` zahteva u sva tri handlera (poruka â€žZahtev nije zadat.") i test za nju.
- Ukupno 24 NUnit testa za saradnike.

### Granica pristupa
OvlaÅ¡Ä‡enje se proverava u Application sloju pri svakoj operaciji (`AddCollaboratorHandler`, `RemoveCollaboratorHandler` i `ListStaffHandler` preko `ITeachingStaffQueries`), a ne u korisniÄkom interfejsu.

### Preostali rad (KT2)
- AtomiÄnost kroz `StaffLock` i konkurentni test na nivou celog sistema (dodavanje je veÄ‡ atomiÄno u repozitorijumu preko `TryAddAsync`)
- Povezivanje sa pravim korisnicima (ST-001/002) umesto privremenog `IUserDirectory`
- Povezivanje sa `Api` i autentifikovanim identitetom (ConsoleUi za sada ima samo demo scenario)

### Zavisnosti od drugih delova
- ST-004 (izvoÄ‘enja): `ICourseOfferingRepository`, stanje izvoÄ‘enja, zajedniÄki `Result`
- ST-001/002 (korisnici, prijava): uloga i aktivnost naloga (`IUserDirectory`)
- ST-005 odgovorni nastavnik (SD): dodela odgovornog nastavnika; u testovima je simulirana
- Ostali delovi (ST-006, ST-008, ST-009, ST-011) koriste `ITeachingStaffQueries` za proveru prava

### Trenutno stanje (vaÅ¾no)
Za ST-005 (deo "saradnici") implementiran je **in-memory tok** (dodavanje, pregled i uklanjanje saradnika na izvoÄ‘enju). Tok se moÅ¾e pokazati kroz demo u ConsoleUi (`--demo-st005`), ali **nije povezan** sa `Api` ni sa autentifikovanim identitetom. U `Program.cs` je dodata samo jedna grana za pokretanje demoa.

PojedinaÄni dijagrami su uklonjeni jer se na veÅ¾bama traÅ¾io zajedniÄki dijagram tima.

## ST-009: Nastavni materijali

Nastavno osoblje izvoÄ‘enja kreira materijal, menja naziv i opis, prilaÅ¾e datoteke, dodaje spoljne veze i objavljuje materijal. DelimiÄna in-memory implementacija; nije kompletan ST-009 (videti *OgraniÄenja*). Poslovni scenario, pravila i preostali rad: [poslovni-scenario.md](docs/st-009-st-010/poslovni-scenario.md).

### Pokretanje

```bash
dotnet run --project src/ConsoleUi -- st-009   # kreiranje, izmena, prilozi i spoljna veza
dotnet run --project src/Api                   # HTTP endpointi (tabela ispod)
dotnet test Solution.sln --filter "FullyQualifiedName~Material|FullyQualifiedName~Attachment"
```

Konzolni scenario radi sa sintetiÄkim nastavnikom i izvoÄ‘enjem; prilozi se Äuvaju u privremenom direktorijumu (`studium-consoleui-attachments`), a podaci o njima u memoriji.

### UraÄ‘eno

- **Domain:** `Material` (nacrt, objavljen, povuÄen), `MaterialAttachment`, `MaterialExternalLink`.
- **Application:** `CreateMaterialHandler`, `UpdateMaterialDetailsHandler`, `PublishMaterialHandler`, `UploadMaterialAttachmentsHandler` i `AttachFileToMaterialHandler`, `RemoveMaterialAttachmentHandler`, `AddMaterialExternalLinkHandler`; `AttachmentUploadPolicy` (tip i veliÄina priloga).
- **Portovi:** `IMaterialRepository`, `IMaterialAttachmentRepository`, `IAttachmentFileStorage`, `IMaterialExternalLinkRepository`, `IOfferingStaffChecker`.
- **Infrastructure:** InMemory repozitorijumi, `LocalDiskAttachmentFileStorage` ([ADR-0001](docs/adr/0001-skladistenje-priloga-materijala.md)), privremeni `InMemoryOfferingStaffChecker`.
- **Api:** `MaterialEndpoints` (kreiranje, otpremanje i uklanjanje priloga); registracija u `src/Api/Program.cs`.
- **ConsoleUi:** `St009Scenario` sa formama za kreiranje, izmenu, otpremanje i spoljnu vezu.
- **GreÅ¡ke:** sluÄajevi upotrebe vraÄ‡aju `MaterialResult` umesto izuzetaka ([ADR-0005](docs/adr/0005-material-result-umesto-izuzetaka-st-009.md)); preostali izuzeci (pri pokretanju u `src/Api/Program.cs`, u konstruktoru `LocalDiskAttachmentFileStorage` i `NotSupportedException` u `ByteCountingStream`) navedeni su kao otvorena pitanja u ADR-0005.

### HTTP endpointi

| Ruta | Namena | Ishodi |
| --- | --- | --- |
| `POST /offerings/{offeringId}/materials` | kreiranje materijala (nacrt) | `201`; `400` neispravan unos; `403` nije osoblje izvoÄ‘enja |
| `POST /materials/{materialId}/attachments` | otpremanje jedne ili viÅ¡e datoteka | `201`; `200` ako deo datoteka nije saÄuvan; `400`; `403`; `404` |
| `DELETE /materials/{materialId}/attachments/{attachmentId}` | uklanjanje priloga | `204`; `400`; `403`; `404` |

Bez prijavljenog korisnika svaki zahtev dobija `401`. Identitet za sada daje demo prijava tima ST-006 (samo Development), dok ST-002 ne doda pravu prijavu. GreÅ¡ke prevodi `MaterialEndpoints.ToHttp`.

### Poslovna pravila

- Materijal pripada konkretnom izvoÄ‘enju predmeta; naziv je obavezan, opis nije. Novi materijal je nacrt.
- UreÄ‘ivati sme samo nastavno osoblje tog izvoÄ‘enja; pravo se proverava u Application sloju nad konkretnim zapisom.
- Objavljuje se samo nacrt.
- Dozvoljeni tipovi i najveÄ‡a veliÄina priloga su u `src/Api/appsettings.json` (`MaterialAttachments`, [ADR-0002](docs/adr/0002-ogranicenje-tipa-i-velicine-priloga.md)). Konfiguraciju proverava `AttachmentUploadPolicy.Create`; neispravna konfiguracija (kod `konfiguracija.neispravna`) zaustavlja pokretanje.
- Neuspelo slanje ne prijavljuje uspeh i ne ostavlja zapis priloga bez datoteke.
- Spoljna veza mora biti puna adresa.
- Odbijena operacija ne menja prethodno vaÅ¾eÄ‡e stanje.

### Integracija sa drugim delovima

| Deo | Smer | Interfejs | Status |
| --- | --- | --- | --- |
| ST-002 prijava | ST-009 koristi | identitet korisnika (`ClaimTypes.NameIdentifier`) | privremeno demo prijava ST-006 |
| ST-005 nastavnici i saradnici | ST-009 koristi | `IOfferingStaffChecker` | privremeni `InMemoryOfferingStaffChecker` |
| ST-006 upis studenata | ST-009 koristi | Älanstvo studenta u izvoÄ‘enju | planirano |
| ST-010 organizacija materijala | ST-010 koristi ST-009 | `Material.Id` | planirano |

### OgraniÄenja

- Objava postoji samo u Application sloju (nema HTTP ni konzolnog ulaza); proverava se testom `PublishMaterialHandlerTests`.
- Izmena materijala i spoljne veze imaju samo konzolni ulaz.
- PovlaÄenje materijala i pregled/preuzimanje za studente nisu implementirani.
- Podaci su u memoriji i gube se po zaustavljanju; datoteke priloga su na lokalnom disku.

### Dijagrami i dokumenti

- [Arhitektura](docs/st-009-st-010/dijagram-arhitekture.png) ([izvor](docs/st-009-st-010/dijagram-arhitekture.drawio)), [tok podataka (DFD nivo 1)](docs/st-009-st-010/dfd.png) ([izvor](docs/st-009-st-010/dfd.drawio))
- [Poslovni scenario ST-009 i ST-010](docs/st-009-st-010/poslovni-scenario.md)
- [ADR-0001](docs/adr/0001-skladistenje-priloga-materijala.md), [ADR-0002](docs/adr/0002-ogranicenje-tipa-i-velicine-priloga.md), [ADR-0003 (predlog)](docs/adr/0003-model-podataka-nastavnih-materijala.md), [ADR-0005](docs/adr/0005-material-result-umesto-izuzetaka-st-009.md)

## Tim 8: ST-013 i ST-014 (pregled pristiglih radova i povratna informacija)

Dijagrami: [arhitektura](docs/tim8/ST-013_ST-014_arhitektura.png), [tok podataka (DFD nivo 1)](docs/tim8/ST-013_ST-014_DFD.png).

### Å ta radi (ST-013)

Nastavno osoblje za izabrani zadatak dobija tri odvojene liste: **Bez predaje**, **Nepregledano** i **Pregledano**. Uz liste dobija i brojaÄe. Liste nastaju povezivanjem Älanstva i predaja, bez praznih fiktivnih radova. VaÅ¾eÄ‡a predaja je poslednja evidentirana (ST-012). BrojaÄi se raÄunaju iz istih listi, pa uvek odgovaraju njihovoj duÅ¾ini.

| Sloj | Kod |
| --- | --- |
| Application | `src/Application/Submissions/SubmissionOverviewService.cs`, `TaskSubmissionReview.cs` (klasifikator i brojaÄi), portovi u `SubmissionReviewPorts.cs` i `IStaffAccessChecker.cs` |
| Infrastructure | `src/Infrastructure/Submissions/InMemorySubmissionReviewStore.cs` (zadaci, Älanstvo, predaje, stanja), `EngagementStaffAccessChecker.cs` (pravo iz angaÅ¾ovanja) |
| Api | `src/Api/Submissions/SubmissionReviewEndpoints.cs`, registracija u `src/Api/Program.cs` |
| ConsoleUi | `src/ConsoleUi/Scenarios/St013Scenario.cs` |
| Demo podaci | `src/Infrastructure/Demo/SubmissionReviewDemo.cs` (10 studenata, 7 predaja, 4 pregledane; stalni ID-jevi) |

### Povezanost sa drugim delovima

| Port (ST-013) | Izvor | Stanje |
| --- | --- | --- |
| `IStaffAccessChecker` | angaÅ¾ovanje (ST-005, `IStaffOfferingsReader` iz US-7.2) | povezano: `EngagementStaffAccessChecker` |
| identitet korisnika | sesija (US-7.5, `Authorization: Bearer`) | povezano: endpointi koriste politiku `StudiumSessionOnly` |
| `IReviewTaskReader` | zadaci (ST-011) | adapter `AssignmentReviewTaskReader` nad `IAssignmentRepository`; u Api-ju joÅ¡ memorijski |
| `IOfferingStudentReader` | Älanstvo (ST-006) | adapter `OfferingStudentReaderAdapter` nad `IEnrollmentRepository`; u Api-ju joÅ¡ memorijski |
| `ISubmittedWorkReader` | predaje (ST-012) | memorijski adapter; `ISubmissionRepository` ST-012 nema Äitanje svih predaja zadatka |
| `IReviewStatusReader` | pregledi (ST-014) | povezano: `PublishedReviewStatusReader` Äita objavljene preglede; demo stanja iz memorijskog skladiÅ¡ta vaÅ¾e dok za predaju nema objavljenog pregleda |

Nastavnik, odgovorni nastavnik i asistent sa aktivnim angaÅ¾ovanjem na izvoÄ‘enju zadatka imaju pristup. Uklonjeno angaÅ¾ovanje, drugo izvoÄ‘enje i student dobijaju `403`.

### Ponovljivo pokretanje

Iz korena repozitorijuma (.NET 8 SDK):

```bash
dotnet restore Solution.sln
dotnet build Solution.sln
dotnet test Solution.sln
```

Samo testovi ST-013. Projekat koristi Microsoft Testing Platform, pa filter ide posle `--`. KlasiÄan `--filter` bez `--` se ne primenjuje i pokreÄ‡e sve testove.

```bash
dotnet test tests/Tests/Tests.csproj -- --filter "FullyQualifiedName~SubmissionReview|FullyQualifiedName~SubmissionOverview|FullyQualifiedName~SubmissionAccessPolicy|FullyQualifiedName~EngagementStaffAccess"
```

**Konzola:**

```bash
dotnet run --project src/ConsoleUi -- st-013
```

OÄekivani ispis (uvek isti, podaci su sintetiÄki):

```text
STUDIUM | ST-013: pregled pristiglih radova (sintetiÄki podaci u memoriji)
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

**API:** pokreni API u Development okruÅ¾enju. Profil iz `launchSettings.json` ga veÄ‡ postavlja.

```bash
dotnet run --project src/Api --urls http://127.0.0.1:5213
```

Pri pokretanju API u terminal ispisuje `Demo token sesije nastavnika (samo Development): <token>`. Demo nastavnik je angaÅ¾ovan na ERS-u, a demo zadatak `13000000-0000-0000-0000-000000000001` je na tom izvoÄ‘enju. U drugom terminalu:

```bash
curl -H "Authorization: Bearer <token>" http://127.0.0.1:5213/api/zadaci/13000000-0000-0000-0000-000000000001/pregled-predaja
curl -H "Authorization: Bearer <token>" http://127.0.0.1:5213/api/predaje/13000000-0000-0000-0002-000000000005
```

Prvi zahtev vraÄ‡a `counts` `{ withoutSubmission: 3, unreviewed: 3, reviewed: 4 }` i tri liste. Kod studenata bez predaje polja predaje su `null`. Svaki red ima ime studenta, vreme predaje (`submittedAt`) i stanje (`state`: `bez-predaje`, `nepregledano` ili `pregledano`). Drugi zahtev otvara predaju studenta 5. Bez tokena oba zahteva vraÄ‡aju `401`. Sa tokenom asistentkinje, koja je uklonjena sa ERS-a, vraÄ‡aju `403`. Za nepoznat zadatak ili predaju vraÄ‡aju `404`. Podaci su u memoriji i resetuju se pri svakom pokretanju.

**Filter:** dodaj `?filter=bez-predaje`, `?filter=nepregledano` ili `?filter=pregledano`. Odgovor tada ima samo jednu listu (`items`), a `counts` i dalje sadrÅ¾i sva tri brojaÄa. Velika i mala slova nisu bitna. Nepoznata ili prazna vrednost filtera vraÄ‡a `400`.

```bash
curl -H "Authorization: Bearer <token>" "http://127.0.0.1:5213/api/zadaci/13000000-0000-0000-0000-000000000001/pregled-predaja?filter=nepregledano"
```

### ST-014: povratna informacija o radu

Model je `PregledRada` (stanja Nacrt i Objavljen, ishodi PrihvaÄ‡en i Potrebna dorada). Pregled se odnosi na konkretnu predaju (`RadId` = ID predaje).

| Endpoint | Ko sme | Ishodi |
| --- | --- | --- |
| `POST /api/reviews/drafts` | nastavno osoblje angaÅ¾ovano na izvoÄ‘enju predaje; postojeÄ‡i nacrt menja samo njegov autor | 200, 400, 401, 403, 404, 409 |
| `POST /api/reviews/publish` | autor nacrta, ako je i dalje angaÅ¾ovan | 200, 400, 401, 403, 404, 409 |
| `GET /api/reviews/{radId}` | student vlasnik predaje i angaÅ¾ovano osoblje; vidi se samo objavljen pregled | 200, 401, 403, 404 |

Pravo pristupa proverava `ReviewAccessGuard` u Application sloju (predaja â†’ zadatak â†’ izvoÄ‘enje â†’ `IStaffAccessChecker`), pa ga endpoint ne moÅ¾e zaobiÄ‡i. Novi rok je obavezan i u buduÄ‡nosti za ishod Potrebna dorada, a zabranjen za PrihvaÄ‡en. Ishod se Å¡alje kao tekst (`"Prihvacen"`, `"PotrebnaDorada"`).

Kod: `src/Domain/Reviews`, `src/Application/Reviews`, `src/Infrastructure/Reviews`, `src/Api/Reviews/ReviewEndpoints.cs`.

Nije povezano: dorada kao nova verzija predaje (`Application/Reviews/Dorada`, `VerzijaPredaje`, `PregledVerzije`). Handleri postoje i testirani su, ali vode sopstvenu evidenciju verzija predaje pored ST-012 i nemaju implementaciju portova `IDoradaRepository` i `IZadatakStatusReader`.

### Otvorena pitanja

- Da li za zadatak na tuÄ‘em izvoÄ‘enju vratiti `403` ili `404`? `403` otkriva da zadatak postoji. ST-007 za tuÄ‘ predmet vraÄ‡a `404`.
- ST-012 treba da ponudi Äitanje svih predaja zadatka, da bi `ISubmittedWorkReader` mogao da Äita njihovu evidenciju. To je promena njihovog ugovora i treba je dogovoriti sa njima.
- Dorada: da li nova verzija rada ide kroz evidenciju predaja ST-012 (nova predaja uz novi rok) ili kroz zaseban model `VerzijaPredaje`? Od toga zavisi povezivanje `PredajDoraduHandler`. `OdobriDoraduHandler` se preklapa sa objavom pregleda sa ishodom Potrebna dorada.
- Nacrt pregleda pripada prvom nastavniku koji ga saÄuva; drugi angaÅ¾ovani nastavnik ne moÅ¾e da ga menja ni objavi. Da li je to namera?

## ST-001: Registracija korisnika i verifikacija email adrese


### Å ta je uraÄ‘eno (obuhvaÄ‡eni deo ST-001)

**US-1.1 â€” Registracija korisnika**
- **Domain:** model korisnika (`src/Domain/Users/User.cs`) sa osnovnim podacima, ulogom i domenskim invarijantama.
- **Application:** komanda i handler za registraciju korisnika (`src/Application/Users/CreateUserCommand.cs`, `CreateUserHandler.cs`) sa proverom validnosti podataka i jedinstvenosti korisnika.
- **Infrastructure:** memorijsko skladiÅ¡te korisnika (`src/Infrastructure/Users/`).
- **Api:** HTTP endpoint za kreiranje korisnika u `src/Api/Users/UserEndpoint.cs` i registracija servisa u `src/Api/Program.cs`.
- **Testovi:** jediniÄni i aplikacioni testovi u `tests/Tests/Application/CreateUserHandlerTests.cs`.

**US-1.7 â€” Unos i potvrda email adrese**
- **Domain:** proÅ¡irenje entiteta korisnika (`src/Domain/Users/User.Email.cs`) za dodelu email adrese, upravljanje statusom potvrde i validaciju verifikacionog toka.
- **Application:** komande i handleri za dodelu email adrese (`SetUserEmailCommand.cs`, `SetUserEmailHandler.cs`) i potvrdu email adrese (`ConfirmUserEmailCommand.cs`, `ConfirmUserEmailHandler.cs`).
- **Api:** REST rute `POST /users/{userId}/email` i `POST /users/{userId}/email/confirm` u `src/Api/Users/UserEndpoint.cs` i DI registracije u `src/Api/Program.cs`.
- **Testovi:** testovi uspeÅ¡nih i odbijenih ishoda verifikacije u `tests/Tests/Application/UserEmailConfirmationTests.cs`.

### Poslovna pravila

- **Obaveznost i ispravnost podataka:** kreiranje korisnika zahteva validne ulazne podatke i dodeljenu ulogu; neispravan unos se odbija pre upisa.
- **Jedinstvenost naloga:** sistem ne dozvoljava registraciju duplikata korisnika niti dodelu veÄ‡ zauzete email adrese; pokuÅ¡aj dupliranja vraÄ‡a kontrolisanu greÅ¡ku bez izmene postojeÄ‡eg stanja.
- **Tok verifikacije email adrese:**
  - Unosom email adrese preko `POST /users/{userId}/email` adresa se povezuje sa korisnikom u nepotvrÄ‘enom stanju i generiÅ¡e se verifikacioni tok.
  - Potvrda preko `POST /users/{userId}/email/confirm` uspeva iskljuÄivo za postojeÄ‡eg korisnika uz ispravan verifikacioni kod.
  - PogreÅ¡an kod, nepostojeÄ‡i `userId` ili nevalidno stanje naloga vraÄ‡aju odgovarajuÄ‡i HTTP status greÅ¡ke (`400 Bad Request` / `404 Not Found` / `409 Conflict`), bez neuhvaÄ‡enih izuzetaka (`500`).

### Javni API ugovori

| Ruta | Namena | OÄekivani ishodi |
| --- | --- | --- |
| `POST /users` | Registracija novog korisnika (US-1.1) | `200 OK` / `201 Created` sa podacima korisnika; `400` / `409` za neispravan unos ili duplikat |
| `POST /users/{userId}/email` | Dodela email adrese korisniku i pokretanje verifikacije (US-1.2) | `200 OK`; `400` za nevalidan format emaila; `404` ako korisnik ne postoji; `409` za duplikat |
| `POST /users/{userId}/email/confirm` | Potvrda dodeljene email adrese verifikacionim kodom (US-1.2) | `200 OK`; `400` za pogreÅ¡an kod ili neispravno stanje; `404` ako korisnik ne postoji |

### Integracija sa drugim delovima

| Deo | Smer | Veza / napomena | Status |
| --- | --- | --- | --- |
| Ostali delovi ST-001 | Dopuna istog zahteva | Izmena podataka profila, deaktivacija/aktivacija naloga i trajno skladiÅ¡te | van obima ovog dela |
| ST-002 prijava i sesije | ST-002 koristi ST-001 | Identitet i uloga registrovanog korisnika sluÅ¾e kao osnova za autentifikaciju | planirano |
| ST-005 saradnici na predmetu | ST-005 koristi ST-001 | Provera postojanja, uloge i aktivnosti naloga umesto privremenog `InMemoryUserDirectory` | planirano |
| ST-007 poÄetni pregled | ST-007 koristi ST-001 | Povezivanje korisniÄkog naloga i statusa aktivnosti sa pregledom izvoÄ‘enja | planirano |

### OgraniÄenja (Å¡ta nije deo ovog koda)

- **Nije kompletan ST-001:** obuhvaÄ‡eni su iskljuÄivo registracija korisnika (US-1.1) i unos/potvrda email adrese (US-1.2); ostale funkcionalnosti iz specifikacije ST-001 nisu implementirane u ovom delu.
- **Memorijsko Äuvanje podataka:** korisnici i stanja verifikacije Äuvaju se iskljuÄivo u memoriji tokom rada aplikacije; po zaustavljanju servera podaci se gube (trajna baza nije povezana).
- **Bez eksternog SMTP servisa:** slanje stvarnih email poruka korisnicima nije implementirano; verifikacija se odvija kroz aplikacioni i API sloj.
- **Bez konzolnog ulaza (`ConsoleUi`):** funkcionalnosti su izloÅ¾ene iskljuÄivo kroz `Api` sloj.

### Pokretanje i provera

```powershell
dotnet build Solution.sln --configuration Release
dotnet exec tests\Tests\bin\Release\net8.0\Tests.dll
```

Pokretanje API servera za ruÄnu proveru ruta (`/users`, `/users/{userId}/email`, `/users/{userId}/email/confirm`):

```powershell
dotnet run --project src\Api\Api.csproj --configuration Release
```

## Tim 6: ST-017 ObaveÅ¡tenja i ST-018 Pretraga sadrÅ¾aja

### Pokretanje

```bash
dotnet run --project src/ConsoleUi -- st-017   # obaveÅ¡tenja: objava zadatka, pregled rada, promena roka, otvaranje
dotnet run --project src/ConsoleUi -- st-018   # pretraga: student i nastavnik pretraÅ¾uju isti katalog
dotnet run --project src/Api                    # API, korisnik se bira zaglavljem X-Demo-UserId
dotnet test
```

### ST-017: ObaveÅ¡tenja (US-01 â€“ US-08)

Student dobija obaveÅ¡tenje kada se na predmetu na koji je aktivno upisan objavi zadatak (US-04) ili promeni rok zadatka (US-02); autor rada dobija obaveÅ¡tenje kada mu je pregled objavljen (US-03). Svako obaveÅ¡tenje ima kljuÄ dogaÄ‘aja, pa isti dogaÄ‘aj ne pravi duplikat za istog primaoca. Korisnik vidi samo svoja obaveÅ¡tenja, najnovija prva (`GET /api/notifications`), moÅ¾e da ih oznaÄi kao proÄitana (`POST /api/notifications/{id}/read`) i da otvori izvor (`POST /api/notifications/{id}/open`). Pri otvaranju se proverava trenutno stanje: ako je sadrÅ¾aj povuÄen ili korisnik viÅ¡e nema pristup predmetu, vraÄ‡a se razlog umesto izvora. OÄekivani neuspeh se ne prijavljuje izuzetkom: koriste se `Result`, `true`/`false`, broj kreiranih obaveÅ¡tenja i ishod sa razlogom.

Kod: `src/Domain/Notifications`, `src/Application/Notifications`, `src/Infrastructure/Notifications`, `src/Api/Controllers/NotificationsController.cs`. Testovi: `tests/Tests/Domain/NotificationTests.cs`, `tests/Tests/Application/*Notif*Tests.cs`, `tests/Tests/Infrastructure/InMemoryNotificationRepositoryTests.cs`, `tests/Tests/Api/NotificationsApiTests.cs`, `tests/Tests/Api/OpenNotificationApiTests.cs`.

### ST-018: Pretraga sadrÅ¾aja (US-09 â€“ US-16)

Jedna pretraga (`GET /api/search?q=â€¦&offeringId=â€¦&types=â€¦`) prolazi kroz izvoÄ‘enja, materijale, zadatke i obaveÅ¡tenja; svaki izvor implementira isti port `ISearchableContentSource`, a `SearchContentHandler` spaja rezultate. Student vidi samo sadrÅ¾aj izvoÄ‘enja na koja je upisan i samo objavljene zadatke; nastavnik vidi i svoje nacrte (`ContentAccessPolicy`, Älanstvo iz upisa preko `EnrollmentMembershipReader`, uloga preko `IUserRoleReader`; nepoznat korisnik se tretira kao student). Prazan upit ili nepoznata vrsta sadrÅ¾aja vraÄ‡a poruku o greÅ¡ci (`SearchQuery.TryCreate`), bez izuzetka.

Kod: `src/Domain/Search`, `src/Application/Search`, `src/Application/Access`, `src/Infrastructure/Search`, `src/Infrastructure/Access`, `src/Api/Controllers/SearchController.cs`. Testovi: `tests/Tests/Domain/SearchQueryTests.cs`, `tests/Tests/Application/ContentAccessPolicy*Tests.cs`, `tests/Tests/Application/SearchContentHandlerTests.cs`, `tests/Tests/Infrastructure/*SearchSource*Tests.cs`, `tests/Tests/Api/SearchApiTests.cs`.

### Dijagrami

Arhitektura i tok podataka za ST-017 i ST-018: `docs/6/`.