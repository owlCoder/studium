# Spisak za prisustvo kroz aplikaciju (ST-032)

Nastavnik za održan termin vidi podobne studente sa trenutnim stanjem i broj studenata za koje još nije uneo prisustvo.

## Zahtev

```
GET /sessions/{sessionId}/attendance
Authorization: Bearer <token sesije>
```

Identitet se uzima samo iz sesije. Zahtev bez prijave se odbija. Spisak vide samo nastavnici i asistenti angažovani na izvođenju termina.

## Odgovori

| Status | Kada |
|---|---|
| 200 | Termin je održan. Vraća se spisak. |
| 401 | Nema prijave ili sesija ne važi. |
| 403 | Korisnik ne predaje na izvođenju termina (npr. student ili nastavnik drugog predmeta). |
| 404 | Termin ne postoji. |
| 409 | Termin nije održan (Planiran ili Otkazan). Poruka: „Spisak podobnih se nudi samo za održan termin.” |
| 503 | Skladište ne može da se pročita (npr. oštećen JSON fajl). Fajl se ne prepisuje. |

Primer odgovora 200, za primer iz specifikacije sa 20 podobnih i 18 unetih:

```json
{
  "sessionId": "…",
  "eligible": 20,
  "entered": 18,
  "unrecorded": 2,
  "students": [
    { "studentId": "…", "state": "Prisutan" },
    { "studentId": "…", "state": "Neevidentirano" }
  ]
}
```

## Pravila

- Na spisku su samo studenti koji su u vreme početka termina bili u ciljnoj grupi ([ADR-0005](../adr/0005-st-032-podobnost-studenata.md)).
- Za termin celog izvođenja na spisku su studenti svih grupa.
- Student bez unosa ima stanje `Neevidentirano`. To nije isto što i `Odsutan` i ne broji se među unetima.

## Ograničenja

- Kada je podešen `TeachingSessions:JsonDataDirectory` (u okruženju Development: `App_Data/st-031-032`), termini i prisustvo se čuvaju u JSON fajlovima `termini.json` i `prisustvo.json` i ostaju posle ponovnog pokretanja ([ADR-0006](../adr/0006-st-031-032-json-skladiste.md)). Bez tog podešavanja, kao i u testovima, čuvaju se u memoriji. Članstvo u grupama je i dalje samo u memoriji.
- Angažovanja na izvođenjima se čitaju iz US-7.2 (tim ST-007) i za sada su demo podaci, dok tim ST-005 ne obezbedi pravu evidenciju.
- Članstvo u grupama vode timovi ST-006 i ST-019. Do njihove implementacije koristi se memorijska zamena.

## Testovi

- `tests/Tests/Application/Attendance/AttendanceSheet*Tests.cs`
- `tests/Tests/Application/Attendance/GetAttendanceSheet*Tests.cs`
- `tests/Tests/Api/TeachingSessions/AttendanceSheet*Tests.cs`
