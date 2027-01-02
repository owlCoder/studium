# ADR-0007: Trajno čuvanje podataka (SQLite) za ST-004 i ST-005

- **Status:** Prihvaćen
- **Datum:** 2026-12-06
- **Vlasnici:** Nikola (tim 5, domen i baza)
- **Pogođene projektne celine:** Infrastructure (ST-004 godine i izvođenja, ST-005 angažovanja), Tests

## Kontekst

Akademske godine, izvođenja i angažovanja nastavnika su se čuvali samo u memoriji (`InMemory...` repozitorijumi), pa su nestajali pri gašenju programa. Zahtev je da podaci ostanu tačni i posle ponovnog pokretanja sistema. Jedinstvenost oznake godine i para (predmet, godina) proveravao je samo `lock` u jednom procesu, što ne važi posle restarta.

## Odluka

Uvodi se SQLite baza u jednom fajlu, preko `Microsoft.Data.Sqlite` i ručno pisanog SQL-a, u `src/Infrastructure/Persistance`. Tri repozitorijuma (`SqliteAcademicYearRepository`, `SqliteCourseOfferingRepository`, `SqliteTeachingAssignmentRepository`) implementiraju **iste interfejse** kao in-memory, pa Domain i Application ostaju nepromenjeni.

Pravila čuva **sama baza**, ne samo kod:

- `AcademicYears.LabelKey` je UNIQUE (oznaka godine bez razlike u veličini slova)
- `CourseOfferings` ima UNIQUE (CourseId, AcademicYearId)
- strani ključevi: izvođenje → godina, angažovanje → izvođenje
- parcijalni UNIQUE indeks: jedno aktivno angažovanje korisnika po izvođenju
- CHECK ograničenja: početak godine prethodi kraju, dozvoljena stanja, arhivirano samo ako je završeno

Prema ADR-0006 u kodu nema izuzetaka za poslovna pravila: `SqliteStore.Create` vraća `Result`, duplikat se vraća kao `false`, a oštećen zapis se ne vraća (`null`). Domenske klase imaju privatne konstruktore, pa se izvođenje pri čitanju vraća istim dozvoljenim prelazima stanja kojima je nastalo. Uklanjanje angažovanja je meko brisanje (`RemovedBy`, `RemovedAt`), pa autorstvo ostaje.

## Posledice

- Koristi: podaci prežive restart; duplikati su nemogući i pri istovremenim zahtevima; tuđi kod nije menjan.
- Kompromisi: nema migracija šeme (`CREATE TABLE IF NOT EXISTS`), pa buduća promena šeme traži ručnu migraciju.
- Rizik: upis izvođenja u nepostojeću godinu odbija baza (strani ključ) izuzetkom; u toku to sprečava `CreateCourseOfferingHandler`, koji prvo proverava godinu.
- `CourseId` nema strani ključ jer se katalog predmeta (ST-003) čuva van ove baze.
- Api i postojeći scenariji i dalje koriste in-memory; SQLite je povezan u demo `--demo-baza` i testove. Povezivanje u Api je odvojen korak.

## Povezanost sa specifikacijom

- **Pogođeni zahtevi:** ST-004, ST-005
- **Promena javnih ugovora i zavisnosti:** nema; isti interfejsi. Novi paket `Microsoft.Data.Sqlite`.
- **Uticaj na čuvanje i migraciju podataka:** novi fajl baze (van Git-a, `.gitignore`); bez migracija.
- **Testovi koji proveravaju odluku:** `tests/Tests/Persistence/SqlitePersistenceTests.cs` (25 testova)

## Razmotrene alternative

- **EF Core:** traži izmene domena (privatni konstruktori bez setera) ili dodatno mapiranje, plus migracije.
- **JSON fajl:** nema pravih ograničenja jedinstvenosti ni stranih ključeva.
- **SQL Server / PostgreSQL:** traže poseban server, otežavaju ponovljivo pokretanje.
- **Ostati na in-memory:** ne zadovoljava zahtev da podaci prežive restart.