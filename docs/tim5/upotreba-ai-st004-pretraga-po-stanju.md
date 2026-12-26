# Upotreba alata veštačke inteligencije – ST-004: pretraga izvođenja po stanju (Andrej Stojadinov, tim 5)

## Alat

Claude (Anthropic), korišćen kao asistent u razgovoru, sa pristupom za čitanje repozitorijuma. AI nije menjao fajlove u repozitorijumu niti slao commit-ove; sve izmene sam unosio, proveravao i commit-ovao sam u Visual Studiju.

## Moj deo koda

- Pretraga izvođenja po stanju: `SearchOfferingsByStateQuery` i `SearchOfferingsByStateHandler` (samo administrator, nepoznato stanje se odbija, rezultat je prazna lista, nikad `null`).
- Čitanje po stanju: metoda `ListByStateAsync(state, includeArchived)` u `ICourseOfferingRepository`, `InMemoryCourseOfferingRepository` i `SqliteCourseOfferingRepository`.
- Testovi: `OfferingSearchByStateTests` (13) i `SqliteOfferingSearchByStateTests` (3, nad SQLite fajlom, sa ponovnim pokretanjem).
- Demo `OfferingSearchDemo` (`--demo-pretraga`) i README odeljak o pretrazi.
- Ranije, u istom ST-004: pregled, pretraga i izmena akademskih godina (`ListAcademicYearsHandler`, `UpdateAcademicYearHandler`), provera administratora za godine (PR #177) i testovi pravila i ovlašćenja za godine.

Repozitorijumi izvođenja (`ICourseOfferingRepository`, InMemory i SQLite implementacija) i `ListByYearAsync` nisu moj kod: autor je Nikola Gligić. Ja sam im dodao samo metodu `ListByStateAsync`. `FullFlowDemo` (`--tok`) je Stefanov; u njemu sam promenio samo jedan poziv zbog provere administratora.

## Za šta je AI korišćen

- Razlaganje stavki sa kartice na fajlove i redosled rada, uz proveru koda koji je Nikola spojio u `main` (`ListByYearAsync`).
- Predlozi koda: `ListByStateAsync` (interfejs, InMemory i SQLite), upit i handler za pretragu, odbijanje nepoznatog stanja kroz `Result`.
- Predlozi testova (pozitivni i negativni scenariji, arhivirana izvođenja, opstanak podataka posle ponovnog pokretanja baze).
- Predlog koda za demo `--demo-pretraga`.
- Nacrt README odeljka i ovog dokumenta.
- Uputstva za Git: nova grana iz najnovijeg `main`-a, commit-ovi i spajanje.
- Provera autorstva u Git istoriji i priprema za odbranu (objašnjenja koda i mogućih pitanja).

## Šta sam radio i proveravao sam

- Svaki predlog sam uneo ručno, pokrenuo `Rebuild`, `dotnet test` i demo (`--demo-pretraga`) i tek tada commit-ovao, u više malih commit-ova (repozitorijum, handler, testovi, SQLite testovi, demo, README).
- Sačekao sam da Nikola spoji `ListByYearAsync` u `main`, uradio `Fetch` i `Pull` i granao sam iz najnovijeg `main`-a, da ne dupliramo kod i ne pravimo konflikt u istim repozitorijumima.
- Pokrenuo sam ceo skup testova i ispis demoa uporedio sa pravilima kartice: pretraga po svakom stanju, arhivirana izvođenja, jasna poruka kad nema izvođenja i odbijanje studenta i nepoznatog stanja.
- Proverio sam da u mom delu koda nema `throw` ni `try/catch` i da handler nikad ne vraća `null` listu; test `Search_NoOfferingsInState_ReturnsEmptyList_NotNull` to dokazuje.
- Ispravio sam grešku u prevođenju testova (`CS0234`, vidi ispod) i proverio da popravka ne menja ponašanje testova.

## Greške AI-ja koje sam uočio i ispravio

- Test fajl je koristio `Domain.Common.Result` i nije se prevodio (`CS0234`), jer u projektu `Tests` postoji namespace `Tests.Domain`; ispravljeno dodavanjem `using Domain.Common;`.
- Test fajl je koristio `null` (kao podrazumevanu vrednost pomoćne metode i u testu bez korisnika), što se ne uklapa u pravilo tima o `null` vrednostima; uklonjeno, pomoćna metoda prima korisnika kao obavezan parametar.
- AI je rekao da su `CreateAcademicYearCommand` i `CreateAcademicYearHandler` moj kod; provera Git istorije je pokazala da ih je napisao Nikola Gligić, a ja sam im dodao proveru administratora.
- AI je rekao da je `--tok` demo moj kod; provera Git istorije je pokazala da je autor Stefan Duka.

## Pravila koja poštujem

- Za svaki deo koda za koji sam odgovoran mogu samostalno da objasnim šta radi i zašto.
- Tokom kontrolnih tačaka i odbrane AI ne koristim, osim uz izričito odobrenje asistenta.