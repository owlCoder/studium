# US-8.7: Forma za pisanje obaveštenja (ST-008, tim 2)

Kao član nastavnog osoblja, želim da u jednoj formi pišem, čuvam i objavljujem obaveštenje, kako bih brzo obavestio studente.

Forma (`obavestenje.html?izvodjenje=<id>`) koristi postojeće rute ST-008: čuvanje nacrta (US-8.2), izmenu nacrta (US-8.5), objavu i povlačenje (US-8.3). Pravo pristupa proverava server (US-8.4), a autor stiže iz sesije (US-7.5), ne iz forme. Osoblje je otvara vezom „Novo obaveštenje” na kartici u sekciji „Predajem”.

| Zadatak | Gde je | Test |
| --- | --- | --- |
| Forma sa poljima za naslov i tekst | `src/Api/wwwroot/obavestenje.html` | `AnnouncementFormPageTests` |
| Dugmad Sačuvaj nacrt i Objavi | `announcement-form.js`, `announcement-api.js` | „Objavi: sačuva pa objavi…”, `announcement-api.test.mjs` |
| Prikaz grešaka validacije uz polje | `show` i `fail` u `announcement-form.js` | „prazna polja: greška ispod svakog polja…” |
| Potvrda pre povlačenja, ugrađena u stranicu | `#announcement-confirm` u `obavestenje.html` | „Povuci: Odustani ne povlači, Da povlači” |

## Tok

1. **Sačuvaj nacrt:** prvi put `POST /api/izvodjenja/{id}/obavestenja` (vraća ID nacrta), svaki sledeći put `PUT /api/obavestenja/{id}` nad istim nacrtom.
2. **Objavi:** prvo sačuva nacrt, pa `POST /api/obavestenja/{id}/objava`. Polja se zaključaju i pojavi se dugme Povuci.
3. **Povuci:** otvara potvrdu na stranici. Tek „Da, povuci” šalje `POST /api/obavestenja/{id}/povlacenje`, a „Odustani” ne šalje ništa.

Greške se ne prijavljuju izuzetkom ni `null` vrednošću: svaki odgovor servera je objekat `{ ok, status, error, id }`. Greška polja (`TitleRequired`, `BodyRequired`) ide ispod polja, a ostale (401, 403, nedostupan server) ispod forme. Prikaz obaveštenja studentu nije deo ove priče (US-8.9); objavljena obaveštenja student dobija preko `GET /api/obavestenja` (US-8.6).

## Ručna provera

U Development okruženju pokreni Api, na početnoj strani unesi demo token nastavnika i na kartici ERS klikni „Novo obaveštenje” (ili otvori `/obavestenje.html?izvodjenje=33333333-0000-0000-0000-000000000001`). Prazna polja daju grešku ispod polja; Objavi pa Povuci → Odustani ne menja ništa, a Da, povuci povlači obaveštenje. Promene su u `src/Api/App_Data/st-008/obavestenja.json`.

Testovi: `node --test "tests/Web/*.test.mjs"` i `dotnet test Solution.sln --filter "FullyQualifiedName~AnnouncementFormPageTests"`.