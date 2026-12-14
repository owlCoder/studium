# US-8.1 Model obaveštenja i migracija (ST-008, tim 2)

Kao razvojni tim, želimo da imamo tabelu za obaveštenja sa svim poljima iz specifikacije, kako bismo mogli da gradimo ostale funkcije (US-8.2–US-8.6).

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Tabela `announcements`: naslov, tekst, autor, izvođenje, stanje | `Domain/Announcements/Announcement.cs`, red u fajlu `Infrastructure/Announcements/AnnouncementRow.cs` | `AnnouncementTests`, `JsonAnnouncementRepositoryTests` |
| Polja `created_at`, `published_at`, `updated_at` | `Announcement` (`CreatedAt`, `PublishedAt`, `UpdatedAt`), pravila vremena u `Validate()` | `Validate_VremeObjave_MoraOdgovaratiStanju`, `Validate_VremePreNastanka_VracaTimesInvalid` |
| Ograničenje stanja na Nacrt, Objavljeno, Povučeno | `AnnouncementState` (`Draft = 1`, `Published = 2`, `Withdrawn = 3`) i `Validate()` | `Validate_SvaTriDozvoljenaStanja_Prolaze`, `Validate_StanjeVanNacrtObjavljenoPovuceno_VracaStateInvalid` |
| Migracija i početni testni podaci | `AnnouncementJsonFile.Load` (fajl verzije 1), `Infrastructure/Demo/AnnouncementDemoData.cs`, poziv na startu u `Program.cs` | `BezFajla_MigracijaPraviFajlSaPocetnimPodacima` |

## Gde se čuva

Trajno, u JSON fajlu (odluka: [ADR-0008](../adr/0008-st-008-obavestenja-json.md)). Putanja je u `src/Api/appsettings.json`:

```json
"Announcements": { "JsonFilePath": "App_Data/st-008/obavestenja.json" }
```

- Putanja je relativna u odnosu na folder iz kog se pokreće Api (u Visual Studiju to je `src/Api`).
- `App_Data` je u `.gitignore`: svako ima svoj fajl, a na GitHub ide samo kod. Zato se fajl ne vidi u Git Changes.
- Fajl se pravi pri pokretanju Api-ja: `Program.cs` odmah posle `builder.Build()` traži `IAnnouncementRepository`, a njegov konstruktor izvršava migraciju.

## Izgled fajla („tabela announcements”)

```json
{
  "version": 1,
  "announcements": [
    {
      "id": "88888888-0000-0000-0000-000000000001",
      "offering_id": "33333333-0000-0000-0000-000000000001",
      "author_id": "aaaaaaaa-0000-0000-0000-000000000002",
      "title": "Vežbe u petak",
      "body": "Vežbe su u petak u 10h, u učionici A1.",
      "state": "Published",
      "created_at": "2026-12-01T09:00:00+00:00",
      "published_at": "2026-12-01T10:00:00+00:00",
      "updated_at": "2026-12-01T10:00:00+00:00"
    }
  ]
}
```

## Pravila tabele

- Svako obaveštenje ima ID, izvođenje i autora (nijedan nije `Guid.Empty`), a naslov i tekst nisu prazni ni samo razmaci.
- Stanje je samo `Draft`, `Published` ili `Withdrawn`.
- Nacrt nema vreme objave: `published_at` je podrazumevana vrednost `0001-01-01T00:00:00+00:00` (u kodu `IsPublishedAtSet == false`). Objavljeno i povučeno moraju imati vreme objave (povučeno zadržava vreme objave).
- `updated_at` i `published_at` nisu pre `created_at`.
- ID je jedinstven, menja se samo postojeći red i ništa se ne briše.
- Nijedno polje nije `null`, kod ne baca izuzetke i nema `try/catch`.

## Migracija i početni podaci

- Ako fajla nema, pravi se fajl verzije 1 sa početnim podacima (`AnnouncementDemoData`): za ERS 2026/27 dva objavljena obaveštenja, jedan nacrt i jedno povučeno. Autor je demo nastavnik.
- Ako fajl postoji, ne puni se ponovo, pa podaci ostaju i posle ponovnog pokretanja.
- Ako je fajl druge verzije ili ima neispravan ili dupli red, čitaju se samo ispravni redovi, a svaki upis vraća `AnnouncementStorageUnavailable`, da se ništa iz fajla ne izgubi.
- Za novi početak: zaustaviti Api i obrisati `src/Api/App_Data/st-008/obavestenja.json`. Pri sledećem pokretanju fajl se ponovo napravi.

## Port za ostale priče ST-008

`Application/Announcements/IAnnouncementRepository.cs`:

| Metoda | Vraća |
| --- | --- |
| `AddAsync(obaveštenje)` | `Result`; neispravno → kod iz `AnnouncementErrorCodes`, postojeći ID → `AnnouncementAlreadyExists` |
| `FindByIdAsync(id)` | obaveštenje ili prazan objekat (`Id == Guid.Empty`) ako ne postoji |
| `ListByOfferingAsync(izvođenje)` | sva obaveštenja izvođenja, u svim stanjima, po vremenu nastanka |
| `UpdateAsync(obaveštenje)` | `Result`; nepostojeće → `AnnouncementNotFound` |

Novo obaveštenje se pravi sa `Announcement.CreateDraft(...)`, a promenjeno sa `Announcement.Restore(...)` (isti ID, novo stanje i vremena). Nijedna metoda ne baca izuzetak i ne vraća `null`.

## Testovi

```bash
dotnet test Solution.sln --filter "FullyQualifiedName~Announcement"
```

- `AnnouncementTests`: nacrt i vremena, prazan objekat, tri dozvoljena stanja, nedozvoljeno stanje, obavezna polja, vreme objave prema stanju, vreme pre nastanka.
- `JsonAnnouncementRepositoryTests` (pravi fajl na disku, nova instanca nad istim fajlom je „restart”): podaci posle restarta, nepostojeće obaveštenje, dupli ID, neispravno obaveštenje, izmena ostaje u fajlu, migracija sa početnim podacima.
- `StudentOfferingsConventionsTests`: u fajlovima modela, porta, tabele i početnih podataka nema `throw` ni `return null`.