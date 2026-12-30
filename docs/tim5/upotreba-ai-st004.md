# Upotreba alata veštačke inteligencije – ST-004: zajednički Result, ugovori sa drugim timovima, veb ulaz za stanje izvođenja, provera pravila tima i dokumentacija (Stefan Duka, tim 5)

Pravila tima za rad uz AI: [pravila-za-ai.md](pravila-za-ai.md).

## Alat

Claude (Anthropic), korišćen kao asistent u razgovoru, sa pristupom za čitanje repozitorijuma i lokalnog projekta. AI nije menjao fajlove u repozitorijumu; sve izmene sam unosio, proveravao i commit-ovao sam u Visual Studiju.

## Moj deo koda

- Zajednički tip `Result` / `Result<T>` uveden u tim 5 i odluka ADR-0006 (sam tip je zajednički za više timova).
- Ugovori sa drugim timovima: `ICourseOfferingLookup` (ST-003), `IOfferingStateReader` (ST-006), `IOfferingStatusReader` i `OfferingStatus` (ST-007), sa memorijskom i SQLite implementacijom i testovima.
- Veb ulaz za stanje izvođenja: `GetOfferingStatusesQuery` i `GetOfferingStatusesHandler` (samo administrator, najviše 100 izvođenja po zahtevu, bez izuzetaka i bez `null`) i `GET /offerings/statuses` (`OfferingStatusEndpoints`), sa testovima handlera i API testovima za 200, 400, 401 i 403.
- Automatska provera pravila tima (`Tim5ConventionsTests`): na svakom PR-u proverava da u kodu tima nema izuzetaka i `try/catch`, da Domain i Application zavise samo ka unutra i da reference projekata idu samo ka unutra.
- Demo celog toka pripreme predmeta (`FullFlowDemo`, `--tok`) i deo `St004Demo`.
- Objedinjavanje timskih dijagrama (arhitektura i DFD) od delova svih članova; svaki član je dao i proverio svoj deo. README sekcije tima 5.

Otvaranje izvođenja (`CreateCourseOfferingHandler`), `CourseOffering.Create`, promena stanja i arhiviranje nisu moj kod: autori su Nikola Gligić i Sara Samardžić.

## Za šta je AI korišćen

- Tumačenje pravila projekta i kontrolnih tačaka.
- Predlozi koda koje sam potom sam unosio i proveravao: zajednički `Result`, ugovori sa drugim timovima, handler i veb ulaz za stanje izvođenja, provera pravila tima.
- Predlozi testova (pozitivni, negativni i granični slučajevi, bez `null`).
- Pomoć pri pregledu PR-ova, spajanju sa `main` granom i pisanju opisa PR-ova, ADR-a i README-a.
- Provera autorstva u Git istoriji radi tačnih dijagrama (dijagrame sam crtao sam u draw.io).
- Pomoć pri planiranju rada tima i raspodeli zadataka.

## Šta sam radio i proveravao sam

- Svaki predlog sam uneo ručno, pokrenuo `dotnet build` i `dotnet test` i tek tada commit-ovao.
- Odluke su donete u timu (npr. da ceo tim koristi jedan `Result` tip, da ST-007 sam povezuje ugovor u svoj deo).
- Dogovorio sam se sa timom ST-007 oko ugovora `IOfferingStatusReader`.
- Pregledao sam kod drugih članova tima i ostavljao komentare na PR-ovima.

## Greške AI-ja koje sam uočio i ispravio

- Predložena zamena u testovima koristila je `Application.Access...`, što se u projektu `Tests` vezivalo za pogrešan namespace (`Tests.Application`); build je pao, ispravljeno dodavanjem `global::`.
- Test koji je pravio `UserContext` sa praznim Id-jem pao je posle spajanja sa `main` granom, jer zajednički `UserContext` sam odbija prazan Id; test je prilagođen.
- Kopija README sekcije navodila je klase koje ne postoje u kodu; uočeno pri razrešavanju konflikta i ispravljeno.
- Predlog da PR pregleda član istog tima nije bio u skladu sa pravilima (potrebno je odobrenje člana drugog tima); ispravljeno.
- AI je zaključio da PR za odgovornog nastavnika (ST-005) nije spojen i predložio zaobilazni kod; PR je bio spojen, samo moja grana nije imala najnoviji `main`. Umesto zaobilaznog koda spojio sam `main` u granu.
- Nova grana je bila napravljena od zastarelog lokalnog `main`-a, pa u njoj nije bilo SQLite koda; uočeno kada fajl nije postojao, rešeno spajanjem `origin/main`.
- Na dijagramima je ranije pisalo da su otvaranje izvođenja i `CourseOffering.Create` moj kod; provera Git istorije je pokazala da su autori Nikola i Sara, pa je autorstvo ispravljeno.
- Pri ispravci dijagrama AI je pogrešno procenio koja strelica postoji; proverio sam na snimku ekrana i dodao onu koja je stvarno nedostajala.
- Predlog `using Domain.Users;` u veb ulazu napravio je dvosmislenost, jer `UserRole` postoji i u `Application.Access` i u `Domain.Users`; build je pao, ispravljeno aliasom `using UserErrors = Domain.Users.UserErrors;`.
- Provera pravila je na grani bez `GetOfferingStatusesQuery` (koji je bio u drugom PR-u) delimično proverena; potvrdio sam je privremenim `throw` u jednom fajlu (test je pao kako treba), pa vratio izmenu.
- Prva procena doprinosa članova tima brojala je samo PR-ove po nazivu grana tima 5 i propustila ranije PR-ove; ponovo je proverena pretragom po autoru na GitHub-u.
- U planu rada su prvo stajali zadaci koji su već bili urađeni (handleri osoblja već su koristili `ListByIdAsync`); posle provere koda plan je ispravljen.

## Pravila koja poštujem

- Za svaki deo koda za koji sam odgovoran mogu samostalno da objasnim šta radi i zašto.
- Tokom kontrolnih tačaka i odbrane AI ne koristim, osim uz izričito odobrenje asistenta.