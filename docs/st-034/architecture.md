# ST-034 Pregled prisustva studenta – dijagram arhitekture

![Dijagram arhitekture ST-034](st-034-arhitektura.png)

Izvorni fajl dijagrama: `st-034-arhitektura.vsdx` (Visio).

Dijagram prikazuje komponente ST-034 po slojevima, interfejse (portove) preko kojih ST-034 čita podatke i veze sa ostatkom sistema STUDIUM. Boje: plavo – kod ST-034; ljubičasto – kod drugih timova; žuto – zajednički tipovi i composition root.

## Komponente i mesto u kodu

| Element na dijagramu | Sloj | Fajl | Odgovornost |
| --- | --- | --- | --- |
| `Program.cs` | Api | `src/Api/Program.cs` | Composition root: `AddAttendanceOverview()` i `MapAttendanceOverviewEndpoints()` |
| `DemoAuthHandler` | Api | `src/Api/Authentication/DemoAuthHandler.cs` (tim ST-006) | Zaglavlje `X-Demo-UserId` → identitet (`NameIdentifier`) |
| `AttendanceOverviewEndpoints` | Api | `src/Api/Attendance/AttendanceOverviewEndpoints.cs` | `GET /offerings/{id}/attendance/me` i `GET /offerings/{id}/attendance`; 401 / 400 / 403 / 200 |
| `GetMyAttendanceHandler` | Application | `src/Application/AttendanceOverview/GetMyAttendanceHandler.cs` | Lični pregled studenta (US1, US3, US4) → `MyAttendanceResult` |
| `GetGroupAttendanceHandler` | Application | `src/Application/AttendanceOverview/GetGroupAttendanceHandler.cs` | Pregled grupe za nastavnika (US2, US4); `GroupAttendanceQuery` → `GroupAttendanceResult` |
| `UserContext`, `UserRole` | Application | `src/Application/Access/` (zajedničko) | Identitet i uloga korisnika koji izvršava operaciju |
| `AttendanceSummary` | Domain | `src/Domain/AttendanceOverview/AttendanceSummary.cs` | `Create(p, o, n)` → `Result`, `FromStates(stanja)`; P / (P + O) × 100; „Nema evidencije” |
| `Result` / `Result<T>` | Domain | `src/Domain/Common/Result.cs` (ADR-0006) | Ishod bez izuzetaka |
| `TeachingSession`, `SessionState` | Domain | `src/Domain/TeachingSessions/` (ST-031) | Termin nastave i njegovo stanje |
| `SessionAttendance`, `AttendanceState` | Domain | `src/Domain/Attendance/` (ST-032) | Evidencija prisustva po terminu |
| `InMemoryTeachingSessionReader` | Infrastructure | `src/Infrastructure/AttendanceOverview/` | Memorijska implementacija `ITeachingSessionReader` |
| `AttendanceOverviewDemoData` | Infrastructure | `src/Infrastructure/AttendanceOverview/` | Sintetički demo podaci (primer iz specifikacije, 80%) |

## Portovi i vlasnici podataka

| Port | Metoda koju ST-034 koristi | Fajl | Implementacija | Vlasnik podataka |
| --- | --- | --- | --- | --- |
| `ITeachingSessionReader` | `ListByOfferingAsync` | `src/Application/AttendanceOverview/` | `InMemoryTeachingSessionReader` | ST-031 |
| `IMembershipReader` | `IsActiveStudentAsync`, `IsEngagedStaffAsync` | `src/Application/Access/` | `InMemoryMembershipReader` | ST-005 / ST-006 |
| `IEligibilityProvider` | `ListEligibleStudentIdsAsync` | `src/Application/Attendance/` | `InMemoryEligibilityProvider` | ST-006 / ST-019 |
| `IAttendanceRepository` | `GetAsync` | `src/Application/Attendance/` | `InMemoryAttendanceRepository` | ST-032 / ST-033 |

Oba handlera koriste sva četiri porta. Portove drugih timova ST-034 samo čita; demo adapteri se registruju sa `TryAdd`, pa ih stvarna implementacija drugog tima ne gubi.

## Testovi

| Test klasa | Sloj | Šta proverava |
| --- | --- | --- |
| `tests/Tests/Domain/AttendanceSummaryTests.cs` | Domain | Formula, zaokruživanje, „Nema evidencije”, odbijanje negativnih brojeva bez izuzetka |
| `tests/Tests/Application/GetMyAttendanceHandlerTests.cs` | Application | Lični pregled: primer 80%, otkazani termini, tuđi zapisi, odbijen pristup |
| `tests/Tests/Application/GetGroupAttendanceHandlerTests.cs` | Application | Pregled grupe: filteri, promena grupe, prazan period, 403 i 400 |
| `tests/Tests/Api/AttendanceOverviewApiTests.cs` | Api | HTTP statusi i telo odgovora; parametar ne može izabrati tuđeg studenta |
