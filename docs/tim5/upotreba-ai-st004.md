# Upotreba alata veštačke inteligencije – ST-004: zajednički Result, ugovori sa drugim timovima, demo toka i dokumentacija (Stefan Duka, tim 5)

## Alat

Claude (Anthropic), korišćen kao asistent u razgovoru, sa pristupom za čitanje repozitorijuma i lokalnog projekta. AI nije menjao fajlove u repozitorijumu; sve izmene sam unosio, proveravao i commit-ovao sam u Visual Studiju.

## Moj deo koda

- Zajednički tip `Result` / `Result<T>` uveden u tim 5 i odluka ADR-0006 (sam tip je zajednički za više timova).
- Ugovori sa drugim timovima: `ICourseOfferingLookup` (ST-003), `IOfferingStateReader` (ST-006), `IOfferingStatusReader` i `OfferingStatus` (ST-007), sa memorijskom i SQLite implementacijom i testovima.
- Demo celog toka pripreme predmeta (`FullFlowDemo`, `--tok`) i deo `St004Demo`.
- Objedinjavanje timskih dijagrama (arhitektura i DFD) od delova svih članova; svaki član je dao i proverio svoj deo. README sekcije tima 5.

Otvaranje izvođenja (`CreateCourseOfferingHandler`), `CourseOffering.Create`, promena stanja i arhiviranje nisu moj kod: autori su Nikola Gligić i Sara Samardžić.

## Za šta je AI korišćen

- Čitanje pravila polaganja i kontrolnih tačaka i pravljenje liste šta KT2 zahteva.
- Predlozi koda: zajednički tip `Result`, prelazak handlera sa izuzetaka na `Result`, interfejsi prema drugim timovima, provera administratora preko `UserContext` (ST-002).
- Sprint „Dovršavanje funkcionalnosti": analiza da li pregled izvođenja za člana pripada ST-004 ili ST-007; predlog da ST-004 umesto toga ponudi ugovor `IOfferingStatusReader` (stanje i arhiviranost) timu ST-007; predlozi koda za ugovor, obe implementacije i testove.
- Predlozi testova (pozitivni i negativni scenariji, prazna lista umesto `null`, opstanak podataka posle ponovnog pokretanja).
- Pregled interfejsa drugih timova na GitHub-u (ST-002, ST-003, ST-006, ST-007) radi usklađivanja ugovora.
- Provera autorstva u Git istoriji svih članova tima i uputstva za ispravku dijagrama arhitekture i DFD-a (izmene sam crtao sam u draw.io).
- Pregled Tapiz board-a i predlog ravnomerne raspodele kartica u timu.
- Pomoć pri spajanju sa `main` granom i pri pisanju opisa PR-ova, ADR-a i README sekcije.
- Pregled PR-ova drugih članova i timova i predlozi komentara za review.
- Predlog koda za demo celog toka (`FullFlowDemo`, `--tok`) i smoke test za njega.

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

## Pravila koja poštujem

- Za svaki deo koda za koji sam odgovoran mogu samostalno da objasnim šta radi i zašto.
- Tokom kontrolnih tačaka i odbrane AI ne koristim, osim uz izričito odobrenje asistenta.