# ADR-0008: Trajno čuvanje obaveštenja na predmetu u JSON fajlu (ST-008)

- **Status:** Predložen
- **Datum:** 2026-12-13
- **Vlasnici:** tim 2, ST-008 (US-8.1; koriste US-8.2–US-8.6)
- **Pogođene projektne celine:** `Domain/Announcements`, `Application/Announcements`, `Infrastructure/Announcements`, `Infrastructure/Demo`, `Api` (`Program.cs`, `appsettings.json`), `tests`

## Kontekst

US-8.1 traži tabelu obaveštenja (naslov, tekst, autor, izvođenje, stanje, `created_at`, `published_at`, `updated_at`), ograničenje stanja na Nacrt, Objavljeno i Povučeno, migraciju i početne testne podatke. Podaci moraju ostati i posle ponovnog pokretanja aplikacije. Asistent je potvrdio da je dozvoljen bilo koji način čuvanja dok god je trajan. U projektu već postoje JSON skladište (ADR-0006, ST-031/032) i SQLite (ADR-0007, ST-004), koji nije povezan sa Api-jem.

## Odluka

- Obaveštenja se čuvaju samo u jednom JSON fajlu (`App_Data/st-008/obavestenja.json`, putanja iz `Announcements:JsonFilePath` u `appsettings.json`). Fajl ima `version` i niz `announcements`, sa imenima kolona iz specifikacije. Nema memorijske verzije tabele.
- Pravila reda su u domenu (`Announcement.Validate()`), a pravila tabele (jedinstven ID, menja se samo postojeći red, ništa se ne briše) u `JsonAnnouncementRepository`. Posle svake izmene upiše se ceo fajl (prvo `.tmp`, pa zamena), a izmena postaje vidljiva tek posle upisa.
- Migracija se izvršava pri pokretanju Api-ja: ako fajla nema, pravi se fajl verzije 1 sa početnim podacima. Fajl druge verzije ili sa neispravnim redom se nikad ne prepisuje (upis vraća `AnnouncementStorageUnavailable`).
- Bez izuzetaka, `try/catch` i `null`: port vraća `Result`, prazan objekat (`Id == Guid.Empty`) ili praznu listu; vreme objave nacrta je `default`, ne `null`.

## Posledice

- Nema novih paketa (koristi se `System.Text.Json`). Ostale priče ST-008 rade samo preko `IAnnouncementRepository`; prelazak na bazu menja samo adapter i jednu registraciju u `Program.cs`.
- Ograničenja čuva kod, a ne baza. Upisuje se ceo fajl, što je dovoljno za broj obaveštenja na predmetima.
- Svako ima svoj lokalni fajl (`App_Data` je u `.gitignore`), a početni podaci su isti jer su u kodu.
- Ako je JSON u fajlu sintaksno pokvaren, Api ne može da se pokrene; fajl se tada obriše i pri sledećem pokretanju ponovo napravi.

## Povezanost sa specifikacijom

- **Pogođeni zahtevi:** ST-008 (US-8.1; osnova za US-8.2–US-8.6)
- **Promena javnih ugovora i zavisnosti:** novi port `IAnnouncementRepository`; bez novih paketa
- **Uticaj na čuvanje i migraciju podataka:** novi JSON fajl, verzija šeme 1, sa početnim podacima
- **Testovi koji proveravaju odluku:** `AnnouncementTests`, `JsonAnnouncementRepositoryTests`, `StudentOfferingsConventionsTests`

## Razmotrene alternative

- **SQLite (ADR-0007):** prava ograničenja u bazi, ali traži izmene tuđe šeme i povezivanje baze sa Api-jem, što još niko nije uradio.
- **PostgreSQL ili MySQL:** traže server baze na svakom računaru i otežavaju pokretanje projekta.
- **Postojeće JSON skladište (ADR-0006):** baca izuzetke, što pravila tima ne dozvoljavaju.
- **Samo memorija:** ne ispunjava zahtev da podaci ostanu posle ponovnog pokretanja.