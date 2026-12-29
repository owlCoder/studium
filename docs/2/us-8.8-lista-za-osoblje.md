# US-8.8 Lista obaveštenja za osoblje (ST-008, tim 2)

Kao član nastavnog osoblja, želim da vidim sva obaveštenja izvođenja sa njihovim stanjem, kako bih znao šta je objavljeno, a šta ne.

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Lista sa oznakom stanja Nacrt, Objavljeno, Povučeno | `ListStaffAnnouncementsHandler` vraća sva obaveštenja izvođenja; oznaku daje `AnnouncementStateLabels.For` (`StateLabel`), a naziv stanja je u `StateName` | `HandleAsync_WhenListed_ShowsStateLabelAuthorAndLastUpdate`, `For_WhenState_ReturnsLabel` |
| Prikaz autora i vremena poslednje izmene | `StaffAnnouncementDto`: `AuthorId`, `IsOwn` (autor je korisnik koji gleda listu) i `UpdatedAt`; lista je poređana po poslednjoj izmeni, najskorija prvo | `HandleAsync_WhenListed_ShowsStateLabelAuthorAndLastUpdate`, `HandleAsync_WhenListed_SortsByLastUpdateNewestFirst` |
| Filter po stanju | parametar `?stanje=nacrt`, `objavljeno` ili `povuceno` (i `Draft`, `Published`, `Withdrawn`); bez parametra vraćaju se sva stanja, a nepoznat filter daje 400 | `HandleAsync_WhenFilterIsDraft_ReturnsOnlyDrafts`, `HandleAsync_WhenFilterIsPublished_ReturnsOnlyPublished`, `HandleAsync_WhenFilterIsWithdrawn_ReturnsOnlyWithdrawn`, `HandleAsync_WhenFilterIsUnknown_ReturnsStateFilterInvalidWithEmptyList` |
| Test: povučeno obaveštenje ostaje vidljivo osoblju | | `HandleAsync_WhenAnnouncementIsWithdrawn_StaffStillSeesIt` |

## Tok

1. `StaffAnnouncementsEndpoint` (`GET /api/izvodjenja/{offeringId}/obavestenja`) uzima korisnika iz sesije; bez sesije odgovor je 401.
2. Slučaj upotrebe (`IListStaffAnnouncements`) prvo proverava da li je korisnik osoblje angažovano na izvođenju (`IAnnouncementAccess.CanWriteAsync`, US-8.4).
3. Čita filter po stanju, pa sva obaveštenja izvođenja preko porta `IAnnouncementRepository` iz JSON fajla `src/Api/App_Data/st-008/obavestenja.json` (US-8.1).
4. Vraća listu sa oznakom stanja, autorom i vremenom poslednje izmene, najskorije izmenjena prvo.

Za razliku od liste za studenta (US-8.6), osoblje vidi i nacrte i povučena obaveštenja. Povlačenje (US-8.3) ne briše zapis, pa povučeno obaveštenje ostaje u listi sa oznakom Povučeno.

Svaki neuspeh je `Result` sa kodom i praznom listom, bez izuzetaka i `null` vrednosti.

| Ishod | HTTP odgovor |
| --- | --- |
| Lista pročitana | 200 i lista (može biti prazna) |
| Nema sesije | 401 |
| Korisnik nije angažovan na izvođenju (student, osoblje drugog predmeta) | 403 `{ "error": "AnnouncementAccessDenied" }` |
| Nepoznat filter (npr. `?stanje=arhiva`) | 400 `{ "error": "AnnouncementStateFilterInvalid" }` |

## Autor

Tim zasad nema trajni imenik korisnika sa imenima, pa lista prikazuje `AuthorId` i oznaku `IsOwn` (moje obaveštenje). Kad imenik bude dostupan, ime se dodaje samo u ovaj DTO, bez izmene pravila.

## Zavisnosti

- Oslanja se na: US-8.1 (tabela obaveštenja, `ListByOfferingAsync`, Mateja), US-8.4 (`CanWriteAsync`, Tamara), US-8.2, US-8.3 i US-8.5 (nastanak, objava, povlačenje i izmena obaveštenja), US-7.2 (angažovanja osoblja).

## Kako probati

Pokrenuti Api (`dotnet run --project src/Api --environment Development`) i uzeti demo token nastavnika iz loga. Za ERS 2026/27:

```
curl.exe -k -H "Authorization: Bearer <token nastavnika>" https://127.0.0.1:<port>/api/izvodjenja/33333333-0000-0000-0000-000000000001/obavestenja
curl.exe -k -H "Authorization: Bearer <token nastavnika>" "https://127.0.0.1:<port>/api/izvodjenja/33333333-0000-0000-0000-000000000001/obavestenja?stanje=povuceno"
```

Prvi zahtev vraća sva obaveštenja sa `stateLabel`, `authorId` i `updatedAt`, a drugi samo povučena (prazna lista ako povučenih još nema). Isti zahtev sa tokenom studenta vraća 403.

## Testovi

- `tests/Tests/Application/Announcements/ListStaffAnnouncementsHandlerTests.cs`: 15 slučajeva (povučeno ostaje vidljivo, oznake, autor i vreme, redosled, filteri, nepoznat filter, bez prava, prazna lista).
- `tests/Tests/Application/Announcements/AnnouncementStateLabelsTests.cs`: oznake stanja i nepoznat filter.
- `tests/Tests/Architecture/StaffAnnouncementsConventionsTests.cs`: produkcioni kod nema `throw`, `return null`, `record`, `??` ni `null!`.