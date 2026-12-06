# ADR-0007: Čuvanje korisnika i lozinki (ST-002)

- **Status:** Predložen
- **Datum:** 2026-12-05
- **Vlasnici:** Jovan Nikodinović (tim 9)
- **Pogođene projektne celine:** ST-002, ST-003 (zaštita kataloga), ST-001 (model korisnika)

## Kontekst

Korisnici su postojali samo u memoriji, u dve odvojene kopije (prijava i provera ovlašćenja), i gubili su se restartom. Zahtev 4.1 traži da potvrđene promene ostanu posle restarta, 4.2 da se lozinke ne čuvaju kao čitljiv tekst, a ST-001 da je korisničko ime jedinstveno bez razlike u veličini slova. Asistent je potvrdio (30.11.2026) da je JSON prihvatljiv umesto baze.

## Odluka

- Port `IUserRepository`, isti kao kod tima ST-001 na `main`, da posle spajanja postoji jedan ugovor.
- `JsonUserRepository` čuva korisnike u `korisnici.json` i implementira i postojeće portove `IUserLookup`, `IPasswordAccountRepository` i `IAccountReader`, pa prijava, promena lozinke i provera ovlašćenja čitaju isto skladište.
- Jedinstven ključ je `lower(username)` (`User.NormalizeUsername`); provera i upis su pod istim zaključavanjem.
- Lozinka se čuva samo kao PBKDF2-SHA256 heš sa solju (`Pbkdf2PasswordHasher`). Vreme se čita samo preko `IClock` (2.4).
- Neispravan fajl se prijavljuje izuzetkom i ne prepisuje se; demo korisnici se upisuju samo kad fajl ne postoji.
- `Users:JsonDataDirectory` (u `launchSettings.json`) uključuje fajl; bez njega skladište radi u memoriji (testovi).

## Posledice

Prelazak na bazu traži samo novu implementaciju `IUserRepository`; handleri se ne menjaju. Ograničenja: fajl koristi jedan proces, a ceo fajl se prepisuje pri svakoj izmeni. Model `User` treba uskladiti sa timom ST-001 pre spajanja u `main`.

## Razmotrene alternative

- SQLite/EF Core odmah: traži dogovor celog tima i nije obavezno.
- Zadržati memorijske kopije: gube se restartom i mogu da se razilaze.

## Testovi i demonstracija

`tests/Tests/Infrastructure/JsonUserRepositoryTests.cs`, `tests/Tests/Infrastructure/Pbkdf2PasswordHasherTests.cs`.

`dotnet run --project src/Api`, prijava `Ana.Petrovic` / `Demo-Lozinka-1`, promena lozinke (`POST /api/auth/change-password`), restart API-ja: stara lozinka se odbija, nova prolazi. Podaci su u `src/Api/App_Data/st-002/korisnici.json`.