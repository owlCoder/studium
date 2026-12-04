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

| Zahtev | Namena | Odbijanja |
|---|---|---|
| `POST /sessions` | Unos termina, stanje Planiran | 400: završetak nije posle početka, izvođenje ne postoji, grupa ne pripada izvođenju |
| `GET /offerings/{id}/sessions?date=gggg-mm-dd` | Aktivni i otkazani termini dana | 400: datum nije zadat ili nije ispravan |
| `POST /sessions/{id}/held` | Termin je održan | 404: termin ne postoji; 409: termin je otkazan |
| `POST /sessions/{id}/cancel` | Termin je otkazan | 404: termin ne postoji; 409: termin je održan |
| `GET /sessions/{id}/attendance` | Spisak za prisustvo | 404: termin ne postoji; 409: termin nije održan |
| `PUT /sessions/{id}/attendance/{studentId}` | Unos ili izmena prisustva | 400: stanje nije Prisutan ili Odsutan; 404; 409: termin nije održan ili student nije podoban |

## Testovi prihvatanja celog toka (`tests/Tests/Acceptance/ApiFlow`)

Rezultate upisati tek posle stvarnog pokretanja `dotnet test Solution.sln`.

| Test | Primer | Rezultat |
|---|---|---|
| `FlowCreateAndHoldAcceptanceTests` | Vežbe za V1 od 10:00 do 11:30 se vide među terminima dana i označavaju kao održane | Passed |
| `FlowAttendanceSheetAcceptanceTests` | Od 20 podobnih uneto je 18; dva su Neevidentirano | Passed |
| `FlowRejectedEntryAcceptanceTests` | Posle odbijenog unosa za nepodobnog studenta spisak je isti kao pre | Passed |
| `FlowCancelAcceptanceTests` | Otkazan termin je u istoriji i ne prima prisustvo | Passed |
| `FlowPlannedSheetAcceptanceTests` | Spisak postoji tek kada je termin održan | Passed |

**Ukupan rezultat `dotnet test Solution.sln`:** 1161 Tests Passed, 0 Tests Failed

## Šta nije obuhvaćeno

- Nema baze. U okruženju Development termini i prisustvo se čuvaju u JSON fajlovima (`App_Data/st-031-032`) i ostaju posle ponovnog pokretanja (ADR-0006); bez tog podešavanja, i u testovima, čuvaju se u memoriji. Članstvo u grupama je i dalje samo u memoriji.
- Proverava se samo prijava. Ko sme da menja termine i prisustvo (svako nastavno osoblje ili samo angažovano na izvođenju) čeka odgovor asistenta.
- Izvođenja, grupe i članstvo dolaze iz memorijskih zamena dok timovi ST-006 i ST-019 ne obezbede pravu implementaciju (issue-i #107 i #108).
- Nema korisničkog interfejsa; rad je moguć samo preko HTTP zahteva.
