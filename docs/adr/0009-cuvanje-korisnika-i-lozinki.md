# ADR-0009: Čuvanje korisnika i lozinki (ST-002)

- **Status:** Predložen
- **Datum:** 2026-12-29
- **Vlasnici:** Jovan Nikodinović (tim 9)
- **Pogođene projektne celine:** ST-002; ST-001 (model korisnika i port `IUserRepository`)

## Kontekst

Korisnici su na `main` postojali samo u memoriji i gubili su se restartom, a model nije imao lozinku. Zahtev 4.1 traži da potvrđene promene ostanu posle restarta, a 4.2 da se lozinke ne čuvaju kao čitljiv tekst. Korisničko ime mora biti jedinstveno bez razlike u veličini slova. Asistent je 30.11.2026. potvrdio da baza nije obavezna i da je JSON prihvatljiv ([ADR-0006](0006-st-031-032-json-skladiste.md)).

## Odluka

- Koristi se postojeći port `IUserRepository` tima ST-001, bez izmena.
- `JsonUserRepository` čuva korisnike u `korisnici.json` preko zajedničke klase `JsonFile`. Pravila (jedinstven ID i `lower(username)`, zabrana deaktivacije poslednjeg administratora) i dalje proverava `InMemoryUserRepository`, pa nisu napisana dva puta.
- Izmena i upis su pod istim zaključavanjem. Ako upis ne uspe, vraća se `UserStorageUnavailable` i poslednje sačuvano stanje.
- Neispravan fajl zaustavlja pokretanje API-ja uz poruku i ostaje netaknut. Početni korisnici se upisuju samo kad fajl ne postoji.
- Lozinka se čuva samo kao PBKDF2-HMAC-SHA256 heš (600.000 iteracija, so od 16 bajtova) kroz port `IPasswordHasher`. Heš je u `User.Password.cs`, posebnom delu `partial` klase `User`.
- Vreme se čita kroz `TimeProvider`, koji `main` već koristi (2.4). Poseban `IClock` se ne uvodi.
- Greške se vraćaju kroz `Result` ([ADR-0006](0006-result-umesto-izuzetaka.md)).
- `Users:JsonFilePath` uključuje fajl; zadat je u `launchSettings.json`, pa važi za `dotnet run` i Visual Studio. Testovi ga ne čitaju i rade u memoriji, da nalozi iz jednog pokretanja ne bi uticali na sledeće.

## Posledice

Prelazak na bazu traži samo novu implementaciju `IUserRepository`. Ograničenja: fajl koristi jedan proces, a ceo fajl se prepisuje pri svakoj izmeni. Aktivacioni kodovi (ST-001) i dalje su u memoriji. Prijava, promena lozinke i postavljanje prve lozinke nisu deo ove odluke; oslanjaju se na `IPasswordHasher` i `User.SetPasswordHash`.

## Razmotrene alternative

- SQLite: koristi ga tim 5 za ST-004, ali baza nije obavezna, a jedna tabela korisnika tražila bi dogovor sa ST-001.
- Zadržati samo memoriju: nalozi se gube restartom.

## Testovi

`JsonUserRepositoryTests`, `Pbkdf2PasswordHasherTests`, `UserPasswordTests`, `UserStorageApiTests`.
