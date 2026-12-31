# US-8.9 Prikaz obaveštenja studentu (ST-008, tim 2)

Kao student, želim da na stranici predmeta čitam obaveštenja, kako bih bio u toku.

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Prikaz naslova, teksta, autora i datuma u formatu dd.MM.yyyy. HH:mm | stranica `obavestenja.html?izvodjenje=<id>`, `student-announcements.js` (datum preko `formatLocalDateTime`, US-8.7); ime autora iz `IAnnouncementAuthorNames` (`UserAnnouncementAuthorNames`), polje `authorName` u odgovoru `GET /api/obavestenja` | „prikazuje naslov, tekst, autora i datum…”, `StudentAnnouncementAuthorTests`, `UserAnnouncementAuthorNamesTests` |
| Razlikovati praznu listu od neuspešnog učitavanja | `loadStudentAnnouncements` vraća `{ ok, status, items }`; prazna lista je `ok: true` bez stavki („Za ovaj predmet još nema obaveštenja.”), a greška servera, 401, odgovor koji nije lista ili nedostupan server su `ok: false` („Obaveštenja trenutno nije moguće učitati.”) | „prazna lista daje poruku…”, „neuspelo učitavanje se razlikuje od prazne liste”, „neispravan JSON ne obara stranicu…” |
| Prilagoditi prikaz za uzak ekran | `pocetna.css`: `.student-announcement*` i `@media (max-width: 30rem)`; tekst čuva redove (`white-space: pre-line`) i lomi duge reči (`overflow-wrap: anywhere`) | ručna provera u pregledaču (uzak prozor ili prikaz telefona) |

## Tok

1. Student na početnoj strani, na kartici u sekciji „Upisan sam”, klikne „Obaveštenja predmeta” (`offering-card.js`).
2. Stranica `obavestenja.html?izvodjenje=<id>` uzima token iz `sessionStorage` (US-7.7) i šalje `GET /api/obavestenja` sa zaglavljem `Authorization: Bearer <token>`. ID studenta se ne šalje; server ga uzima iz sesije.
3. Server vraća samo objavljena obaveštenja izvođenja na kojima student ima aktivno članstvo (US-8.6), uz ime autora. Kada autor nije poznat, prikazuje se „Nastavno osoblje”.
4. Stranica zadržava obaveštenja izabranog izvođenja i prikazuje ih od najnovijeg, uz poruku za praznu listu ili za neuspeh.

Bez izuzetaka i `null` vrednosti: JS ne baca i ne hvata izuzetke (neuspeh `fetch`-a i neispravan JSON postaju `ok: false`), a C# deo vraća opšti naziv autora umesto praznog imena.

## Zavisnosti

- Oslanja se na: US-8.6 (`GET /api/obavestenja`, Milena), US-7.7 (token sesije i kartica), US-8.7 (`formatLocalDateTime`), korisnički nalozi (`IUserRepository`) za ime autora.
- Ne koristi `GET /api/obavestenja/{id}` (US-8.11), jer lista već sadrži ceo tekst.
- Postojeća veza „Obaveštenja” na kartici i dalje radi proveru pristupa (US-7.10); nova veza „Obaveštenja predmeta” otvara ovu stranicu.

## Kod i testovi

- Kod: `src/Api/wwwroot/obavestenja.html`, `src/Api/wwwroot/js/obavestenja.js`, `src/Api/wwwroot/js/student-announcements.js`, `src/Api/wwwroot/js/offering-card.js`, `src/Api/wwwroot/css/pocetna.css`, `src/Application/Announcements/IAnnouncementAuthorNames.cs`, `src/Infrastructure/Announcements/UserAnnouncementAuthorNames.cs`, `src/Application/Announcements/ListStudentAnnouncementsHandler.cs`, `src/Application/Announcements/StudentAnnouncementDto.cs`
- Testovi: `tests/Web/student-announcements.test.mjs` (8), `tests/Tests/Application/Announcements/StudentAnnouncementAuthorTests.cs` (2), `tests/Tests/Infrastructure/Announcements/UserAnnouncementAuthorNamesTests.cs` (2)
- Pokretanje: `node --test "tests/Web/*.test.mjs"` i `dotnet test Solution.sln`
