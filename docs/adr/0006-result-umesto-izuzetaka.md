# ADR-0006: Result umesto izuzetaka u poslovnim pravilima


- **Status:** Prihvaćen

- **Datum:** 2026-11-30

- **Vlasnici:** Stefan Duka (tim 5)

- **Pogođene projektne celine:** ST-004 (izvođenja i akademske godine), ST-005



## Kontekst



Asistent predmeta je naložio da se u kodu ne koriste izuzeci za poslovna pravila. Pravila polaganja navode neobrađene izuzetke i nepredvidivo ponašanje programa kao eliminacioni kriterijum.



Kod ST-004 je do tada odbijao neispravne operacije bacanjem `ArgumentException`, `InvalidOperationException` i `UnauthorizedAccessException`, a demo i testovi su ih hvatali. Pored toga, članovi tima počeli su da prave sopstvene tipove rezultata (npr. `OfferingResult`), što bi dovelo do dupliranog koda i konflikata pri spajanju.



## Odluka



Uvodi se jedan zajednički tip `Result` / `Result<T>` u `Domain/Common/Result.cs`:



- `Result.Success()` / `Result.Failure("poruka")` za operacije bez povratne vrednosti,

- `Result<T>.Success(vrednost)` / `Result<T>.Failure("poruka")` za operacije koje vraćaju vrednost (npr. Id novog zapisa).



Pravila:



- Domenski entiteti se prave preko fabričke metode `Create(...)` koja vraća `Result<T>`; konstruktor je privatan, pa neispravan objekat ne može da nastane (primer: `CourseOffering.Create`).

- Metode koje menjaju stanje vraćaju `Result` (primer: `CourseOffering.ChangeState`), a pri neuspehu stanje ostaje nepromenjeno.

- Handleri u `Application` sloju vraćaju `Result` / `Result<T>` i ne bacaju izuzetke.

- Ulazi (`ConsoleUi`, `Api`) čitaju `IsSuccess` i `Error` i prikazuju razlog odbijanja.

- Testovi proveravaju `IsSuccess` / `IsFailure` / `Error` umesto `Assert.Throws`.



Tip je u `Domain` sloju jer ga koriste i domen i aplikacioni sloj, a `Domain` ne zavisi ni od jednog drugog sloja.



## Posledice



- **Koristi:** program se ne prekida pri neispravnom unosu; razlog odbijanja je deo povratne vrednosti; ceo tim koristi isti tip, pa nema dupliranog koda ni konflikata.

- **Kompromisi:** pozivalac mora da proveri `IsSuccess` (rezultat se može zanemariti); `Value` se čita samo pri uspehu.

- **Rizici:** zajednički ugovor `UserContext` sa `main` grane i dalje baca izuzetak za prazan Id; akademske godine su u međuvremenu prebačene na `Result`.



## Povezanost sa specifikacijom



- **Pogođeni zahtevi:** ST-004, ST-005

- **Promena javnih ugovora i zavisnosti:** `CreateCourseOfferingHandler.HandleAsync` vraća `Result<Guid>` umesto `Guid`; `CourseOffering` se pravi preko `Create(...)`.

- **Uticaj na čuvanje i migraciju podataka:** nema.

- **Testovi koji proveravaju odluku:** `ResultTests`, `CourseOfferingTests`, `CourseOfferingStateTests`, `CourseOfferingArchiveTests`, `OfferingScenarioTests`, `OfferingAuthorizationTests`, `St004DemoSmokeTests`.



## Razmotrene alternative



- **Zadržati izuzetke i hvatati ih u ulaznom sloju:** odbijeno jer je u suprotnosti sa zahtevom asistenta i greška se lako previdi.

- **Poseban tip rezultata za svaku celinu (npr. `OfferingResult`):** odbijeno zbog dupliranja i konflikata između grana; tim je izabrao jedan opšti tip.

- **Gotova biblioteka (npr. FluentResults):** odbijeno jer uvodi spoljnu zavisnost za vrlo malu funkcionalnost.

