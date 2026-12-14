# Upotreba alata veštačke inteligencije – ST-004 izvođenja (Stefan Duka, tim 5)



## Alat



Claude (Anthropic), korišćen kao asistent u razgovoru, sa pristupom za čitanje lokalnog repozitorijuma. AI nije menjao fajlove u repozitorijumu; sve izmene sam unosio, proveravao i commit-ovao sam u Visual Studiju.



## Za šta je AI korišćen



- Čitanje pravila polaganja i kontrolnih tačaka i pravljenje liste šta KT2 zahteva.

- Predlozi koda: zajednički tip `Result` / `Result<T>`, `CourseOffering.Create`, prelazak handlera sa izuzetaka na `Result`, interfejsi prema drugim timovima (`ICourseOfferingLookup` za ST-003, `IOfferingStateReader` za ST-006), provera administratora preko `UserContext` (ST-002).

- Predlozi testova (pozitivni i negativni scenariji, provera da odbijena operacija ne menja podatke).

- Pregled interfejsa drugih timova na GitHub-u (ST-002, ST-003, ST-006) radi usklađivanja ugovora.

- Uputstva za izmene dijagrama arhitekture i DFD-a (izmene sam crtao sam u draw.io).

- Pomoć pri razrešavanju konflikata sa `main` granom i pri pisanju opisa PR-ova, ADR-a i README sekcije.

- Pregled PR-ova drugih članova i timova (vraćanje obrisanih testova, odgovorni nastavnik ST-005) i predlozi komentara za review.
- Dijagnoza zašto se testovi ne pokreću lokalno (podešavanje `EnableNUnitRunner` uz preview verziju .NET-a) i komanda kojom se ipak pokreću.
- Predlog koda za demo celog toka pripreme predmeta (`FullFlowDemo`, argument `--tok`) i smoke test za njega.
- Uputstva za usklađivanje ADR-0006, DFD-a, dijagrama arhitekture i README-a posle spajanja promene stanja i arhiviranja, i za proveru projekta iz svežeg klona.

## Šta sam radio i proveravao sam



- Svaki predlog sam uneo ručno, pokrenuo `Build` i `Run All Tests` i tek tada commit-ovao.

- Odluke su donete u timu (npr. da ceo tim koristi jedan `Result` tip, koji PR ide u `main`).

- Pregledao sam kod drugih članova tima i ostavljao komentare na PR-ovima.



## Greške AI-ja koje sam uočio i ispravio



- Predložena zamena u testovima koristila je `Application.Access...`, što se u projektu `Tests` vezivalo za pogrešan namespace (`Tests.Application`); build je pao, ispravljeno dodavanjem `global::`.

- Test koji je pravio `UserContext` sa praznim Id-jem pao je posle spajanja sa `main` granom, jer zajednički `UserContext` sam odbija prazan Id; test je prilagođen.

- Kopija README sekcije navodila je klase koje ne postoje u kodu (`ChangeOfferingStateHandler`, `ListCourseOfferingsHandler`); uočeno pri razrešavanju konflikta i ispravljeno.

- Predlog da PR pregleda član istog tima nije bio u skladu sa pravilima (potrebno je odobrenje člana drugog tima); ispravljeno.

- AI je zaključio da PR za odgovornog nastavnika (ST-005) nije spojen i predložio zaobilazni kod; PR je bio spojen, samo moja grana nije imala najnoviji `main`. Umesto zaobilaznog koda spojio sam `main` u granu.
- Pri pregledu PR-ova AI je više puta čitao zastarelu verziju stranice i javljao da izmena nema; proverio sam na GitHub-u i tražio ponovni pregled.

## Pravila koja poštujem



- Za svaki deo koda za koji sam odgovoran mogu samostalno da objasnim šta radi i zašto.

- Tokom kontrolnih tačaka i odbrane AI ne koristim, osim uz izričito odobrenje asistenta.

