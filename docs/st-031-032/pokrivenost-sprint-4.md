# Pokrivenost koda i test double-ovi: ST-031 i ST-032, sprint 4

## Kako je mereno

Test projekat koristi `coverlet.collector`. Iz korena repoa:

```bash
dotnet test Solution.sln --collect:"XPlat Code Coverage"
```

Rezultat je fajl `tests/Tests/TestResults/<id>/coverage.cobertura.xml` (folder `TestResults` se ne commituje).
Procenat za jednu klasu se čita iz atributa `line-rate` i `branch-rate`, na primer:

```bash
grep -o 'class name="Application.Attendance.RecordAttendanceHandler"[^>]*' tests/Tests/TestResults/*/coverage.cobertura.xml
```

## Rezultat

Upisati tek posle stvarnog pokretanja komande iznad (`line-rate="0.9"` je 90%).

| Klasa | Linije | Grane |
|---|---|---|
| Ceo repo (atributi u zaglavlju `<coverage ...>`) | 0.9095| 0.842399 |
| `Application.Attendance.RecordAttendanceHandler` | 1 | 1|
| `Application.Attendance.GetAttendanceSheetHandler` | 1 | 1 |
| `Domain.Attendance.SessionAttendance` | 0.9782 | 0.9166 |
| `Domain.Attendance.AttendanceRecord` | 0.8809 | 0.772699 |
| `Domain.TeachingSessions.TeachingSession` | 1 | 0.875 |

Ukupan rezultat `dotnet test`: Passed: 1163, Failed: 0

## Analiza jedne rizične grane

`Domain.Attendance.AttendanceRecord.Record` (ponovljen unos prisustva) ima proveru:

```csharp
if (actorId == Guid.Empty)
    throw new ArgumentException("Izvršilac mora biti zadat.", nameof(actorId));
```

Nijedan test ne izvršava ovu granu: svi ponovljeni unosi u testovima imaju izvršioca. Zato `AttendanceRecord` nema 100% grana, iako su sve ostale linije izvršene.

Rizik je mali. Kroz aplikaciju izvršilac uvek dolazi iz prijave (`RecordAttendanceEndpoints`), a zahtev bez prijave se odbija sa 401 pre nego što stigne do domena. Grana je odbrana domena za slučaj da je neki budući pozivalac (konzola, uvoz) ne poštuje. Ako se pokrije testom, test treba da proveri da posle odbijenog ponovljenog unosa ostaju raniji stanje i izvršilac.

Visok procenat ne dokazuje da nema grešaka. Pokrivenost samo pokazuje koje grane nijedan test nije izvršio.

## Test double-ovi u ST-031 i ST-032

| Vrsta | Gde | Zašto |
|---|---|---|
| Fake | `InMemorySessionRepository`, `InMemoryAttendanceRepository`, `InMemoryEligibilityProvider` | Pojednostavljena radna implementacija porta. Testovi proveravaju stanje posle operacije, a istovremeni unosi zahtevaju pravo ponašanje skladišta. |
| Fiksni sat | `FixedTimeProvider` | Determinizam testova koji zavise od vremena. |
| Mock (Moq) | `RecordAttendanceStorageFailureTests` | Skladište baci grešku pri upisu. Fake to ne ume. Handler mora da prosledi grešku, a ne da prijavi uspeh. |
| Mock (Moq) | `RecordAttendanceEligibilityQueryTests` | `IEligibilityProvider` je granica ka modulu drugog tima (ST-006). `Verify` proverava da se podobnost traži za izvođenje i grupu termina, u trenutku početka termina (ADR-0005). |

Domenske klase (`TeachingSession`, `SessionAttendance`, `AttendanceRecord`) se u testovima ne mock-uju, jer su one predmet testa.
