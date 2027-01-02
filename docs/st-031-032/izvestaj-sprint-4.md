# Izveštaj sprinta 4: ST-031 i ST-032 kroz aplikaciju

Cilj sprinta: nastavnik kroz aplikaciju, uz prijavu, unosi termine i vodi prisustvo.

## Storyji

| Član | Story | SP |
|---|---|---|
| Član 1 | Spisak za prisustvo | 3 |
| Član 2 | Termini za izabrani dan | 3 |
| Član 3 | Održan ili otkazan kroz aplikaciju | 3 |
| Član 4 | Unos termina | 3 |
| Član 5 | Unos prisustva kroz aplikaciju | 3 |
| Član 6 | Ceo tok kroz aplikaciju | 3 |

## Endpointi

Svi traže prijavu sesijom (`Authorization: Bearer <token>`). Bez prijave odgovor je 401.

Termine i prisustvo izvođenja unose i menjaju, i spisak za prisustvo vide, samo nastavnici i asistenti angažovani baš na tom izvođenju. Ostali prijavljeni korisnici, i studenti, dobijaju 403 („Pristup odbijen”) i ništa se ne menja. Angažovanja se čitaju iz US-7.2 tima ST-007 (`IStaffOfferingsReader`), bez izmene njihovog ugovora; korisnik uklonjen sa izvođenja gubi pristup. Pregled termina za dan traži samo prijavu.

| Zahtev | Namena | Odbijanja |
|---|---|---|
| `POST /sessions` | Unos termina, stanje Planiran | 400: završetak nije posle početka, izvođenje ne postoji, grupa ne pripada izvođenju, nema početka ili završetka, ograničenja ulaza (ispod); 403: korisnik ne predaje na izvođenju |
| `GET /offerings/{id}/sessions?date=gggg-mm-dd` | Aktivni i otkazani termini dana | 400: datum nije zadat ili nije tačno u obliku gggg-mm-dd (npr. 07.11.2026 se odbija) |
| `POST /sessions/{id}/held` | Termin je održan | 403; 404: termin ne postoji; 409: termin je otkazan |
| `POST /sessions/{id}/cancel` | Termin je otkazan | 403; 404: termin ne postoji; 409: termin je održan |
| `GET /sessions/{id}/attendance` | Spisak za prisustvo | 403; 404: termin ne postoji; 409: termin nije održan |
| `PUT /sessions/{id}/attendance/{studentId}` | Unos ili izmena prisustva | 400: stanje nije Prisutan ili Odsutan, napomena duža od 1000 znakova; 403; 404; 409: termin nije održan ili student nije podoban |

Unos termina i unos prisustva sami čitaju telo zahteva (`TeachingRequestBody`): neispravan JSON ili polje pogrešnog oblika (npr. datum „sutra”) daju 400, telo koje nije JSON daje 415, uvek sa porukom na srpskom, a ne tehničkim ispisom izuzetka.

Svi endpointi vraćaju 503 („Podaci trenutno ne mogu da se sačuvaju ili učitaju. Pokušajte ponovo.”) kada JSON skladište ne može da se upiše ili pročita: pun disk, folder samo za čitanje ili oštećen fajl. Uzrok se upisuje u log, a oštećen fajl se ne prepisuje. Ako upis ne uspe, ni izmena ne ostaje u memoriji: sledeći zahtev ponovo čita fajl, pa aplikacija ne prikazuje ništa što nije sačuvano. Kada se fajl popravi, sledeći zahtev ga učita bez ponovnog pokretanja. Ako drugi program (npr. antivirus) na trenutak drži fajl, upis se ponavlja do 6 puta.

### Ograničenja ulaza

Specifikacija ih ne propisuje. Uvedena su da neispravan ili preveliki zahtev ne bi bio sačuvan; proveravaju se samo na ulazu API-ja (`TeachingInputLimits`), pa ne menjaju domen ni već sačuvane podatke. **Vrednosti su predlog tima i treba ih potvrditi sa asistentom.**

| Podatak | Ograničenje |
|---|---|
| Početak i završetak termina | obavezni; godina od 2000. do 2100. |
| Vrsta nastave | najviše 100 znakova |
| Mesto održavanja | najviše 200 znakova |
| Napomena uz prisustvo | najviše 1000 znakova |

## Testovi prihvatanja celog toka (`tests/Tests/Acceptance/ApiFlow`)

Rezultate upisati tek posle stvarnog pokretanja `dotnet test Solution.sln`.

| Test | Primer | Rezultat |
|---|---|---|
| `FlowCreateAndHoldAcceptanceTests` | Vežbe za V1 od 10:00 do 11:30 se vide među terminima dana i označavaju kao održane | Passed |
| `FlowAttendanceSheetAcceptanceTests` | Od 20 podobnih uneto je 18; dva su Neevidentirano | Passed |
| `FlowRejectedEntryAcceptanceTests` | Posle odbijenog unosa za nepodobnog studenta spisak je isti kao pre | Passed |
| `FlowCancelAcceptanceTests` | Otkazan termin je u istoriji i ne prima prisustvo | Passed |
| `FlowPlannedSheetAcceptanceTests` | Spisak postoji tek kada je termin održan | Passed |

**Ukupan rezultat `dotnet test Solution.sln`** (lokalno, Windows, Release, 4.12.2026): ukupno 1504, prošlo 1501, palo 0, preskočeno 3

## Šta nije obuhvaćeno

- Nema baze. U okruženju Development termini i prisustvo se čuvaju u JSON fajlovima (`App_Data/st-031-032`) i ostaju posle ponovnog pokretanja (ADR-0006); bez tog podešavanja, i u testovima, čuvaju se u memoriji. Članstvo u grupama je i dalje samo u memoriji.
- Angažovanja na izvođenjima (ko predaje šta) su demo podaci iz US-7.2 dok tim ST-005 ne obezbedi pravu evidenciju. Pravilo „samo osoblje angažovano na izvođenju” je odluka tima; potvrditi sa asistentom.
- Izvođenja, grupe i članstvo dolaze iz memorijskih zamena dok timovi ST-006 i ST-019 ne obezbede pravu implementaciju (issue-i #107 i #108).
- Nema korisničkog interfejsa; rad je moguć samo preko HTTP zahteva.
