# US-7.1 Upit izvođenja za studenta (ST-007, Sprint 1)
 
Prijavljeni student dobija listu izvođenja na koja je aktivno upisan, sa nazivom predmeta i akademskom godinom.
 
| Kriterijum | Gde je urađeno | Test |
| --- | --- | --- |
| Model izvođenja i članstva | `src/Domain/Offerings/Offering.cs`, `src/Domain/Enrollments/Membership.cs`, `MembershipStatus.cs` | `MembershipTests` |
| Upit aktivnih izvođenja studenta | port `IStudentOfferingsReader`, `ListStudentOfferingsHandler` | `ListStudentOfferingsHandlerTests` |
| ID studenta samo iz sesije | `GET /api/student/izvodjenja` u `src/Api/Home/HomeEndpoints.cs` (`ClaimTypes.NameIdentifier`) | `HomePageEndpointTests.Pocetna_IdDrugogStudentaUZahtevu_SeIgnorise` |
| Prekinuto članstvo se ne prikazuje, ali ostaje sačuvano | `Membership.Terminate()`, filter u `JsonStudentOfferingsReader` | `MembershipTests`, `JsonStudentOfferingsReaderTests.PrekinutoClanstvo_SeIzostavlja` |
| Isto izvođenje samo jednom, sortirano | `DistinctBy`, pa godina (najnovija prva), pa naziv u `ListStudentOfferingsHandler` | `ListStudentOfferingsHandlerTests`, `JsonStudentOfferingsReaderTests.DvostrukiUpis_VracaSeJednom` |
| Trajno čuvanje | `JsonStudentOfferingsReader`, `StudentOfferingsJsonFile` | `JsonStudentOfferingsReaderTests` |
| Arhivirana izvođenja (ST-004) se ne prikazuju | `NonArchivedStudentOfferingsReader` | `NonArchivedStudentOfferingsReaderTests` |
 
## Ishodi
 
| Situacija | Kod | HTTP |
| --- | --- | --- |
| Uspeh | `Result.Success(lista)` | 200 |
| Nema studenta (`Guid.Empty`) | `StudentRequired` | 401 |
| Klijent je prekinuo zahtev | `RequestCancelled` | 499 |
| Student bez upisa | prazna lista | 200 |
 
Kod greške handler vraća praznu listu, pa nema `null` vrednosti ni izuzetaka.
 
## Gde se čuva
 
Trajno, u JSON fajlu `src/Api/App_Data/st-007/izvodjenja.json` (putanja `StudentOfferings:JsonFilePath`). Fajl ima predmete (`courses`), izvođenja (`offerings`) i članstva (`memberships`, stanje `Active` ili `Terminated`). Ako fajla nema, `StudentOfferingsJsonFile.EnsureCreated` ga pri pokretanju Api-ja napravi sa početnim podacima. `App_Data` je u `.gitignore`. Početni podaci se vraćaju skriptom `scripts/seed-st007-st008.sh` (ili `.ps1`).
 
Demo student je upisan na ERS 2026/27 i OIB 2026/27, a članstvo na ERS 2025/26 je prekinuto, pa dobija dva izvođenja.
 
## Zavisnosti
 
- **Na šta se oslanja:** US-7.5 (sesija), ST-004 (`IOfferingStatusReader`, arhivirana izvođenja).
- **Ko koristi port `IStudentOfferingsReader`:** US-7.2 i US-7.4 („Upisan sam” na početnoj strani), US-7.7 (kartice), US-8.6 (lista obaveštenja za studenta), ST-011 i ST-012.
 