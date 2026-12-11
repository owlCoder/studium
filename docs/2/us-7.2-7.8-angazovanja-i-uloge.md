\# US-7.2 i US-7.8 Angažovanja i prikaz za nastavno osoblje (ST-007, Sprint 1 i 2)



Korisnik koji predaje vidi izvođenja na kojima je angažovan, sa svojom ulogom, odvojeno od izvođenja na koja je upisan kao student.



| Kriterijum | Gde je urađeno | Test |

| --- | --- | --- |

| Upit nad aktivnim angažovanjima prijavljenog korisnika | `src/Application/Engagements/IStaffOfferingsReader.cs`, `src/Infrastructure/Engagements/InMemoryStaffOfferingsReader.cs` | `InMemoryStaffOfferingsReaderTests.cs` |

| Naziv predmeta, akademska godina i uloga | `TeachingOfferingDto` (`Role`, `RoleName`) | `ListActive\_WhenUserIsAssigned\_ReturnsRoleCourseNameAndAcademicYear` |

| Uklonjen saradnik se izostavlja, a zapis ostaje | `src/Domain/Staff/TeachingAssignmentService.cs` (`Remove`), `TeachingAssignment.IsActive` | `TeachingAssignmentServiceTests.cs`, `ListActive\_WhenAssignmentWasRemoved\_OmitsThatOffering` |

| Dve liste bez duplikata, najviša uloga po izvođenju | `src/Application/Engagements/ListMyOfferingsHandler.cs` | `ListMyOfferingsHandlerTests.cs` |

| Sekcije „Predajem” i „Upisan sam”, oznaka uloge na kartici | `js/home-sections.js`, `src/Application/Home/RoleLabels.cs`, `js/offering-card.js` | `home-sections.test.mjs`, `offering-card-role.test.mjs`, `StaffRoleLabelTests.cs` |

| Demo sesije nastavnika i asistentkinje | `src/Infrastructure/Demo/DemoSession.cs`, `DemoData.cs` | `DemoStaffSessionTests.cs` |

| Bez izuzetaka i bez `null` | `Result` sa kodovima iz `MyOfferingsErrorCodes` i `TeachingAssignmentErrorCodes` | `MyOfferingsConventionsTests.cs` |



\## Tok podataka



```mermaid

sequenceDiagram

&#x20;   actor K as Nastavnik ili asistent

&#x20;   participant P as Pregledač (home-sections.js)

&#x20;   participant API as Api: GET /pocetna

&#x20;   participant H as US-7.4 GetHomeOverviewHandler

&#x20;   participant Q as US-7.2 IMyOfferingsQuery

&#x20;   participant S as IStaffOfferingsReader

&#x20;   participant U as US-7.1 IStudentOfferingsReader



&#x20;   K->>P: otvara početnu stranu

&#x20;   P->>API: GET /pocetna, Authorization: Bearer <token>

&#x20;   API->>H: HandleAsync(userId iz sesije)

&#x20;   H->>Q: HandleAsync(userId)

&#x20;   alt prazan ID ili otkazan zahtev

&#x20;       Q-->>H: Result neuspeh (UserRequired / RequestCancelled), prazne liste

&#x20;   else ispravan zahtev

&#x20;       Q->>S: aktivna angažovanja (uklonjena izostavljena)

&#x20;       Q->>U: aktivna članstva

&#x20;       Q-->>H: Result uspeh { teaching, enrolled }, najviša uloga, bez duplikata

&#x20;   end

&#x20;   H-->>API: JSON { teaching, enrolled } sa oznakom uloge

&#x20;   API-->>P: odgovor

&#x20;   P-->>K: sekcija „Predajem” sa oznakom uloge i sekcija „Upisan sam”

```



\## Zavisnosti u Sprintu 1 i 2



\- \*\*Na šta se US-7.2 i US-7.8 (Marko) oslanjaju:\*\* US-7.1 (upit upisanih izvođenja), US-7.5 (sesija), US-7.7 (kartica izvođenja), zajednički `Result` iz `src/Domain/Common`.

\- \*\*Šta se nadovezuje:\*\*

&#x20; - US-7.4 (Tamara): `GET /pocetna` koristi `IMyOfferingsQuery`;

&#x20; - US-7.10 (Tamara): provera pristupa koristi `IMyOfferingsQuery`;

&#x20; - US-7.12 (Milena): testovi prihvatanja nad celom stranom;

&#x20; - ST-005: `ResponsibleTeacherRules` koristi `TeachingAssignment`.



\## Pokretanje demonstracije



```bash

dotnet run --project src/Api --environment Development

```



1\. U logu potražiti red `Demo token sesije nastavnika (samo Development): ...` i kopirati token.

2\. Otvoriti adresu koju API ispiše, uneti token u polje „Token sesije” i kliknuti „Prijava”.

3\. U sekciji „Predajem” prikazuju se ERS („Odgovorni nastavnik”) i OIB („Nastavnik”).

4\. Ponoviti sa tokenom iz reda `Demo token sesije asistentkinje`: vidi se samo OIB („Asistent”); ERS se ne prikazuje jer je uklonjena sa tog izvođenja.

5\. Sa tokenom studenta vidi se samo sekcija „Upisan sam”, bez oznake uloge.



\## Testovi



```bash

dotnet test Solution.sln

node --test "tests/Web/\*.test.mjs"

```

