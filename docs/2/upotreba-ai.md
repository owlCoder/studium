# Upotreba AI alata (tim 2)

Kratka evidencija odluka donetih uz AI alat: šta je traženo, šta je prihvaćeno ili odbijeno i čime je provereno.

## Oblik zapisa

- **Zadatak:** šta je traženo.
- **Alat:** alat i način rada.
- **Kontekst:** datoteke i testovi.
- **Predlog AI alata:** sažetak predloga.
- **Odluka tima:** prihvaćeno ili odbijeno, sa razlogom.
- **Provera:** izvršena komanda ili test.

## Mateja Klincov (US-7.1, US-7.7, US-8.1, US-8.7)

Alat: Claude (Anthropic), razgovor.

### 1. Mermaid dijagram toka (US-7.7) — prihvaćeno

- **Zadatak:** prikazati tok od početne strane do kartica, i kada sesija ne važi.
- **Kontekst:** `pocetna.js`, `home-api.js`, `GET /pocetna`.
- **Predlog AI alata:** `sequenceDiagram` sa granom za odgovor 401 umesto izuzetka.
- **Odluka tima:** prihvaćeno; u `docs/2/us-7.7-kartice-izvodjenja.md`.
- **Provera:** poređenje dijagrama sa kodom.

### 2. Model obaveštenja i JSON tabela (US-8.1) — prihvaćeno

- **Zadatak:** model, port tabele i migracija, uz trajno čuvanje.
- **Kontekst:** `AGENTS.md`, `Domain.Common.Result`, ADR-0006, ADR-0007.
- **Predlog AI alata:** `Validate()` vraća `Result`, nepostojeće obaveštenje je prazan objekat, tabela u JSON fajlu sa verzijom.
- **Odluka tima:** prihvaćeno; zapisano u ADR-0008.
- **Provera:** Run All u Visual Studiju; nastaje `obavestenja.json`.

### 3. Memorijsko skladište i `try/catch` (US-8.1) — odbijeno

- **Zadatak:** gde čuvati obaveštenja i kako obraditi oštećen fajl.
- **Kontekst:** `AnnouncementJsonFile.cs`, pravila tima.
- **Predlog AI alata:** dodatna memorijska implementacija i `try/catch` pri čitanju.
- **Odluka tima:** odbijeno; zahtev je trajno čuvanje, a pravila ne dozvoljavaju `try/catch`.
- **Provera:** test `UpisanoObavestenje_OstajePosleRestarta`.

### 4. Uklanjanje `null`, `!` i izuzetaka (ST-007) — prihvaćeno

- **Zadatak:** zameniti `null`, `??`, `?.`, `!`, `try/catch` i `throw` u mom kodu.
- **Kontekst:** grana `feature/st-007-pocetni-pregled-korisnika`.
- **Predlog AI alata:** `is` provere i prazni objekti u C#, `.then(uspeh, neuspeh)` u JavaScript-u, `fake-dom` bez `null`.
- **Odluka tima:** prihvaćeno; zajednički `Result<T>` (ST-004) nije menjan.
- **Provera:** Run All i `node --test tests/Web/` (90/90); commit `34b2336`.

### 5. Izgled forme i JavaScript (US-8.7) — prihvaćeno

- **Zadatak:** izgled forme za pisanje obaveštenja i objašnjenje kako JavaScript moduli rade zajedno.
- **Kontekst:** `obavestenje.html`, `pocetna.css`, `announcement-form.js`.
- **Predlog AI alata:** raspored forme kroz `flex` u postojećem `pocetna.css`, pravilo `.confirm-panel[hidden]` da se potvrda ne vidi pre klika, i objašnjenje modula, `import`/`export` i fabričke funkcije.
- **Odluka tima:** prihvaćeno; stil je dodat u postojeći CSS, bez novog fajla.
- **Provera:** ručno u pregledaču (polja, greške ispod polja, potvrda povlačenja) i `node --test "tests/Web/*.test.mjs"`.

## Marko Đurić (US-7.2, US-7.8, US-8.2, US-8.8)

Alat: Claude (Anthropic), razgovor.

### 1. Usklađivanje ST-007 sa materijalima (US-7.2, US-7.8) — prihvaćeno

- **Zadatak:** prepisati angažovanja i prikaz izvođenja bez izuzetaka, `null` i `record`, po uzoru na Logger Blogger.
- **Kontekst:** `AGENTS.md`, `Domain.Common.Result`, `TeachingAssignmentService`, `ListMyOfferingsHandler`.
- **Predlog AI alata:** pravila vraćaju `Result` sa kodom greške, prazan objekat umesto `null`, port `IMyOfferingsQuery` između endpointa i handlera.
- **Odluka tima:** prihvaćeno; zajednički `Result<T>` (ST-004) nije menjan.
- **Provera:** Run All i `node --test tests/Web/`; commit `5782759`.

### 2. Angažovanja u JSON fajlu (US-7.2) — prihvaćeno, uz izmenu

- **Zadatak:** angažovanja trajno čuvati umesto u memoriji, kao US-7.1.
- **Kontekst:** `StudentOfferingsJsonFile.cs` (Mateja), `DemoData.cs`, `Program.cs`.
- **Predlog AI alata:** `StaffOfferingsJsonFile` sa verzijom i migracijom, `JsonStaffOfferingsReader`, a stara metoda `CreateStaffOfferingsReader` da se zameni.
- **Odluka tima:** JSON prihvaćen; zamena metode odbijena jer ju je koristio test drugog tima, pa su ostale obe metode.
- **Provera:** `dotnet test` (0 palih), `curl` za nastavnika i asistentkinju; commitovi `e8efa0a`, `744b9a8`.

### 3. Oštećen JSON fajl (US-7.2, pregled PR 274) — prihvaćeno

- **Zadatak:** oštećen ili nepotpun fajl angažovanja ne sme da obori prijavu.
- **Kontekst:** primedbe na PR 274, `ActivitiesJsonFile.cs` (Svetislav).
- **Predlog AI alata:** `catch (JsonException)` i provera tabela daju prazne tabele; zajednički `Infrastructure.Persistence.JsonFile` ne koristiti jer baca izuzetak.
- **Odluka tima:** prihvaćeno, isto kao u `ActivitiesJsonFile`; postojeći fajl se nikad ne prepisuje.
- **Provera:** testovi `ListActive_WhenFileIsDamaged_ReturnsEmptyList` i `EnsureCreated_WhenFileIsDamaged_DoesNotOverwriteIt`; commit `922f18c`.

### 4. Čuvanje nacrta (US-8.2) — prvi predlog odbijen

- **Zadatak:** endpoint i slučaj upotrebe za nacrt obaveštenja.
- **Kontekst:** grana `feature/model-i-pravila`, `Announcement.Validate` (US-8.1), `IAnnouncementAccess` (US-8.4).
- **Predlog AI alata:** prvo sopstveni repozitorijum u memoriji i posebna provera prava, zatim samo handler nad postojećim portovima.
- **Odluka tima:** prvi predlog odbijen jer su repozitorijum (JSON) i provera prava već postojali; prihvaćen handler koji koristi Matejin `IAnnouncementRepository` i Tamarin `CanWriteAsync`.
- **Provera:** `CreateAnnouncementDraftHandlerTests` (8 slučajeva), CI na PR-u; commitovi `171085f`, `2be2948`.

### 5. Lista obaveštenja za osoblje (US-8.8) — prihvaćeno, uz izmenu

- **Zadatak:** lista sa stanjem, autorom, vremenom izmene i filterom po stanju.
- **Kontekst:** `ListByOfferingAsync` (US-8.1), `IUserDirectory` (drugi tim).
- **Predlog AI alata:** `AnnouncementStateLabels` za oznake i filter, `StaffAnnouncementDto`, endpoint sa `?stanje=`.
- **Odluka tima:** prihvaćeno; ime autora iz `IUserDirectory` odbijeno jer je taj imenik u memoriji, pa se prikazuju `AuthorId` i `IsOwn`.
- **Provera:** `ListStaffAnnouncementsHandlerTests` (15 slučajeva), `dotnet test`; commitovi `bb53613`, `d26b91a`.


## Tamara Erić (US-7.4, US-7.10, US-8.4, US-8.10)

Alat: Claude (Anthropic), razgovor.

### 1. Uklanjanje izuzetaka i `null` (US-7.4, US-7.10) — prihvaćeno

- **Zadatak:** servis početnog pregleda i veze ka sadržaju bez `throw`, `null` i `record`.
- **Kontekst:** `GetHomeOverviewHandler`, `CheckContentAccessHandler`, `OpenTaskLinkReader`, `offering-links.js`.
- **Predlog AI alata:** `Result` sa kodom greške, prazni objekti, `Where(...).ToArray()` umesto `FirstOrDefault`.
- **Odluka tima:** prihvaćeno; Uroševe datoteke (ST-011) nisu menjane.
- **Provera:** Run All i `node --test tests/Web/`; commitovi `8a2a504`, `f5f2046`.

### 2. Ovlašćenja osoblja (US-8.4) — prihvaćeno

- **Zadatak:** obaveštenja piše i objavljuje samo osoblje angažovano na izvođenju.
- **Kontekst:** `IStaffOfferingsReader` (US-7.2), pravo objave iz ST-030.
- **Predlog AI alata:** zajednički port `IAnnouncementAccess` (`CanWriteAsync`, `CanPublishAsync`) za sve priče ST-008; provera pre provere stanja, 403 bez sadržaja.
- **Odluka tima:** prihvaćeno; koriste ga US-8.2, US-8.3 i US-8.5.
- **Provera:** `StaffAnnouncementAccessTests`; commit `4fa6982`.

### 3. Prava objave u memoriji (US-8.4) — odbijeno

- **Zadatak:** gde čuvati pravo objave asistenta.
- **Kontekst:** `InMemoryPublishRightStore`, ADR-0008.
- **Predlog AI alata:** memorijska evidencija prava.
- **Odluka tima:** odbijeno; tim čuva podatke trajno, pa je napravljen `JsonPublishRightStore`.
- **Provera:** `JsonPublishRightStoreTests` (pravo ostaje posle restarta); commit `6f0345b`.

### 4. Sistemsko obaveštenje pri objavi (US-8.10) — prihvaćeno, uz izmenu

- **Zadatak:** pri objavi svakom studentu jedno sistemsko obaveštenje (ST-017).
- **Kontekst:** `INotificationRecorder`, `INotificationRecipientReader` (tim 6), `AnnouncementPublicationEndpoints` (US-8.3).
- **Predlog AI alata:** `AnnouncementPublishedNotifier` po uzoru na `AssignmentPublishedNotifier`, koji vraća `0` kada nema slanja.
- **Odluka tima:** povratak `0` odbijen; vraća se `Result` sa kodom `AnnouncementNotPublished`.
- **Provera:** `AnnouncementPublishedNotifierTests`; commit `2cbd047`.


## Milena Resanović (US-7.6, US-7.12, US-8.6, US-8.12)

Alat: Claude (Anthropic), razgovor.

### 1. Registar podržanih funkcija (US-7.6) — prihvaćeno

- **Zadatak:** jedno mesto koje odlučuje koje vrste aktivnosti sistem podržava i kako izgleda veza ka njima, da se nepodržane vrste ne broje i nemaju vezu.
- **Kontekst:** `OpenActivityRule` (US-7.3), `GetHomeOverviewHandler` (US-7.4), slojevi Domain, Application i Infrastructure.
- **Predlog AI alata:** `FeatureRegistry` u Domain sloju sa rečnikom po oznaci vrste, konkretna lista u `SupportedFeatures` (Infrastructure), šablon veze u svakoj vrsti, a `Create` vraća `Result` sa kodom greške i praznim registrom umesto izuzetka.
- **Odluka tima:** prihvaćeno; nova vrsta aktivnosti dodaje se jednim redom u listu, bez izmene registra.
- **Provera:** `FeatureRegistryTests`, `FilterSupportedActivitiesHandlerTests`, `SupportedFeaturesConventionsTests`; commitovi `6a44321`, `cb600e3`, `8e25809`, `f18b6e0`.

### 2. Testovi prihvatanja ST-007 (US-7.12) — prihvaćeno, uz izmenu

- **Zadatak:** proveriti ceo početni pregled nad pravim komponentama tima, promenu roka, odsustvo keša i vreme odgovora za 10 izvođenja.
- **Kontekst:** komponente US-7.1–US-7.10, specifikacija ST-007.
- **Predlog AI alata:** fake izvor `MutableActivitySource` sa promenom roka, testovi servisa i HTTP testovi preko `WebApplicationFactory`; uz to middleware za zabranu keša, test predaje zadatka i prag od 200 ms za vreme odgovora.
- **Odluka tima:** testovi prihvaćeni; middleware, test predaje i prag odbijeni, jer ih kriterijumi priče ne traže, a specifikacija ne navodi granicu vremena odgovora.
- **Provera:** `St007AcceptanceTests`, `HomeEndpointAcceptanceTests`; medijana 2,2 ms i p95 8,4 ms na commitu `142d28f`; commit `67af3a4` (uklonjen prag); obrisani testovi vraćeni kroz PR 174.

### 3. Lista obaveštenja za studenta (US-8.6) — prvi predlog odbijen

- **Zadatak:** objavljena obaveštenja izvođenja na kojima student ima aktivno članstvo, najnovija prvo.
- **Kontekst:** `IAnnouncementRepository` (US-8.1), `IStudentOfferingsReader.ListActiveForStudentAsync` (US-7.1).
- **Predlog AI alata:** handler nad postojećim portovima i test sa Moq za oba porta; DTO kao `record`, bez endpointa i bez dokumentacije.
- **Odluka tima:** handler i test prihvaćeni; posle Markovog pregleda `record` zamenjen klasom (pravilo tima), dodati `GET /api/obavestenja` i dokumentacija. U dokumentaciji ispravljena tvrdnja da moj test proverava aktivno članstvo; to proverava test US-7.1 `PrekinutoClanstvo_SeIzostavlja`.
- **Provera:** `ListStudentAnnouncementsHandlerTests`; commitovi `7e56aa6`, `b79847f`, `2659891`, `1fbad0a`, `f0f392c`.

### 4. Uklanjanje `null`, `??`, `?.` i `!` (US-7.6, US-7.12, US-8.12) — prihvaćeno

- **Zadatak:** ukloniti sve `null` vrednosti, `??`, `?.`, `!` i `string?` iz mog koda i testova.
- **Kontekst:** moji fajlovi na grani `feature/prikaz-i-zastita`, testovi konvencija tima.
- **Predlog AI alata:** ukloniti provere na `null` i kodove `ActivityTypesRequired`, `ActivityTypeRequired` i `ActivitiesRequired` koji su postojali samo zbog njih; handler filtriranja vraća pregled bez `Result`, jer više nema neuspeha; test konvencija brani `null`, `??`, `?.` i `string?`; HTTP testovi proveravaju zaglavlja kao tekst.
- **Odluka tima:** prihvaćeno; zajednički `Result<T>` (ST-004) nije menjan.
- **Provera:** Run All u Visual Studiju (svi testovi prošli); commit `c90c00f`.

### 5. Testovi prihvatanja ST-008 (US-8.12) — prihvaćeno, uz izmenu

- **Zadatak:** proveriti tok nacrt → objava → izmena → povlačenje sa vremenom svakog koraka i listu obaveštenja za studenta.
- **Kontekst:** handleri US-8.2–US-8.6, `JsonAnnouncementRepository`, `JsonStudentOfferingsReader`.
- **Predlog AI alata:** testovi na nivou servisa nad pravim komponentama, privremeni JSON fajlovi i sat koji test pomera; ID nacrta čitan iz `AnnouncementDraftDto`, uz `Guid.Empty` kao zamensku vrednost.
- **Odluka tima:** prihvaćeno; zamenska vrednost `Guid.Empty` odbijena, ID se čita iz sačuvanog zapisa.
- **Provera:** `St008AcceptanceTests` (3 od 3 prošla); commitovi `50031c6`, `c90c00f`; izveštaj `docs/2/us-8.12-testovi-prihvatanja.md`.


## Svetislav Dimitrijević (US-7.3, US-7.9, US-8.3, US-8.9)

Alat: Claude (Anthropic), razgovor.

### 1. Uklanjanje `null`, `??`, `?.` i `!` (US-7.3, US-7.9) — prihvaćeno

- **Zadatak:** ukloniti `??`, `?.`, nullable tipove i `null!` iz modela, pravila i testova otvorenih aktivnosti, kao i `null` iz JS testa bedža.
- **Kontekst:** `Activity`, `OpenActivityRule`, testovi brojača i pravila, `OpenActivitiesConventionsTests`, `offering-card-badge.test.mjs`.
- **Predlog AI alata:** vrsta aktivnosti bez `?.` i `??`, `EffectiveDeadline` preko niza rokova umesto `DateTimeOffset?`, polja testova inicijalizovana odmah, `FindRepositoryRoot` po Matejinom obrascu, JS test bez polja umesto `null`.
- **Odluka tima:** prihvaćeno; ponašanje pravila nije promenjeno.
- **Provera:** Run All u Visual Studiju, `node --test "tests/Web/*.test.mjs"`; commitovi `d3a90ed`, `a7ad112`.

### 2. JSON skladište aktivnosti (US-7.3, US-7.9) — prihvaćeno, uz izmenu

- **Zadatak:** prebaciti aktivnosti, predaje i pojedinačne rokove iz memorije u trajni JSON fajl.
- **Kontekst:** `InMemoryActivityStore`, Matejin `StudentOfferingsJsonFile` (US-7.1), `Program.cs`, pregled PR 274 (Nikola).
- **Predlog AI alata:** `ActivitiesJsonFile` i `JsonActivityStore` nad istim tri porta, migracija pri pokretanju, bez izmene brojača i pravila; prvi predlog je oštećen JSON ostavljao bez obrade uz obrazloženje da ADR-0006 zabranjuje `try/catch`.
- **Odluka tima:** prihvaćeno, uz izmenu posle pregleda: fajl druge verzije ili bez tabele se ne prepisuje (`ActivitiesStorageUnavailable`), prazni redovi se preskaču, a oštećen JSON se hvata samo na granici prema fajlu (`catch (JsonException)`, kao ADR-0005), jer obrazloženje o ADR-0006 nije bilo tačno. Uz to je vraćena registracija `TimeProvider`, koju je izmena `Program.cs` slučajno uklonila.
- **Provera:** `JsonActivityStoreTests`, Run All (2457 testova), pokretanje Api-ja; commitovi `19c5cb9`, `2b7b435`, `eced7be`, `3fb17e7`, `9b90678`, `90f0e6c`, `1e9d2a3`.

### 3. Objava i povlačenje obaveštenja (US-8.3) — prihvaćeno, uz izmenu

- **Zadatak:** prelazi Nacrt → Objavljeno i Objavljeno → Povučeno, odbijanje ostalih prelaza i ponovljena objava bez duplikata.
- **Kontekst:** model `Announcement` (US-8.1), `IAnnouncementRepository`, `IAnnouncementAccess.CanPublishAsync` (US-8.4).
- **Predlog AI alata:** domenski servis `AnnouncementPublication`, dva handlera i dva endpointa, nedozvoljen prelaz kao 409 sa kodom i porukom.
- **Odluka tima:** prihvaćeno; posle dogovora tima `result.Value!` zamenjen sa `is not Announcement`.
- **Provera:** `AnnouncementPublicationTests` (6), `PublishAnnouncementHandlerTests` (5), `WithdrawAnnouncementHandlerTests` (4); commitovi `7f33218`, `c274859`, `1b5489c`, `d17db1a`, `8ccf077`.

### 4. Prikaz obaveštenja studentu (US-8.9) — prihvaćeno, uz izmenu

- **Zadatak:** stranica sa obaveštenjima izvođenja za studenta (naslov, tekst, autor, datum), razlika između prazne liste i neuspeha, prikaz za uzak ekran.
- **Kontekst:** `GET /api/obavestenja` (US-8.6), `offering-card.js`, `formatLocalDateTime`, dijagrami ST-008.
- **Predlog AI alata:** stranica `obavestenja.html` i modul `student-announcements.js` sa rezultatom `{ ok, status, items }`, port za ime autora uz Milenin handler, i preusmerenje postojeće veze „Obaveštenja” na novu stranicu.
- **Odluka tima:** stranica, modul i port prihvaćeni; preusmerenje odbijeno, jer veza „Obaveštenja” ima svoju ulogu (provera pristupa, US-7.10), pa je dodata posebna veza „Obaveštenja predmeta” na studentskoj kartici. `GET /api/obavestenja/{id}` se ne koristi, jer lista već ima ceo tekst. Mateji i Tamari javljeno je da je njihov test `offering-links.test.mjs` prilagođen novoj vezi.
- **Provera:** `node --test "tests/Web/*.test.mjs"` (104 od 104), `StudentAnnouncementAuthorTests`, `UserAnnouncementAuthorNamesTests`, ručno u pregledaču; commitovi `3fdf998`, `43929b7`.
