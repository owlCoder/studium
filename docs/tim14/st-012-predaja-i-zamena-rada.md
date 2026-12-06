# ST-012: Predaja i zamena predatog rada

Ovaj dokument opisuje predaju individualnog rada i zamenu predatog rada kroz API, za KT2. Pregled sopstvene predaje je opisan u [st-012-pregled-sopstvene-predaje.md](st-012-pregled-sopstvene-predaje.md).

## Predaja individualnog rada: članstvo

| Kriterijum | Implementacija i automatska provera |
| --- | --- |
| 7. Samo student sa aktivnim članstvom na predmetu može da preda rad. | `SubmitWorkHandler` pita `IEnrollmentChecker` pre provere stanja i roka. `HandleAsync_StudentNotActiveMember_IsRejectedAndNotSaved` i `Submit_StudentWithoutActiveMembership_IsForbiddenAndNothingIsSaved`. |

## Zamena predatog rada: kriterijumi prihvatanja

| Kriterijum | Implementacija i automatska provera |
| --- | --- |
| 1. Student može da zameni svoju predaju novom verzijom pre isteka roka. | `ReplaceSubmissionHandler`. `HandleAsync_ReplacesOwnSubmissionWithNewVersion`, `HandleAsync_ReplacedExactlyAtDeadline_IsAccepted`. |
| 2. Nakon zamene, kao važeća se prikazuje nova predaja. | `InMemorySubmissionRepository.ReplaceAsync` menja zapis koji vraća `FindCurrentAsync`. `HandleAsync_AfterReplace_NewSubmissionIsShownAsCurrent`, `SubmitThenReplace_OwnSubmissionShowsNewVersion`. |
| 3. Za jedan zadatak student uvek ima samo jednu važeću predaju. | Repozitorijum čuva jedan zapis po paru zadatak i student. `ReplaceAsync_StudentStillHasOnlyOneCurrentSubmission`. |
| 4. Ako zamena ne uspe, prethodna predaja ostaje važeća i dostupna. | `ReplaceAsync` menja zapis samo ako je stara predaja i dalje važeća. `HandleAsync_EmptyNewVersion_KeepsPreviousSubmission`, `HandleAsync_RepositoryFails_PreviousSubmissionStaysCurrent`, `HandleAsync_RejectedAfterDeadline_PreviousSubmissionStaysAvailable`, `ReplaceAsync_WhenCurrentIsNotTheStoredOne_KeepsPreviousSubmission`, `Replace_AfterDeadline_IsRejectedAndPreviousSubmissionStays`. |
| 5. Sistem ne dozvoljava zamenu nakon isteka roka. | `HandleAsync_ReplacedAfterDeadline_IsRejected`. |
| 6. Sistem ne dozvoljava zamenu za zadatak u stanju „Zatvoren“. | `HandleAsync_AssignmentClosed_IsRejected`. |
| 7. Student može da zameni samo sopstvenu predaju. | Student se uzima iz prijave (`ICurrentUser`), a predaja se traži samo za tog studenta. `HandleAsync_CannotReplaceAnotherStudentsSubmission`, `ReplaceAsync_ForAnotherStudent_IsRejectedAndKeepsPreviousSubmission`. |

## Integracija sa drugim modulima

- `AssignmentInfoReader` implementira `IAssignmentReader` i čita zadatak iz evidencije zadataka ST-011 (`IAssignmentRepository`).
- `MembershipEnrollmentChecker` implementira `IEnrollmentChecker` i čita članstvo preko `IMembershipReader`, koji koristi upise iz ST-006.
- `SubmissionClock` implementira `IClock`.
- Predaja, zamena i pregled koriste isti `ISubmissionRepository`.

## API

Identitet dolazi iz prijave, nikad iz zahteva.

`POST /api/assignments/{assignmentId}/submissions` predaje rad.

`PUT /api/assignments/{assignmentId}/submissions/me` menja važeću predaju novom verzijom.

Telo zahteva: `text` i `attachments` sa poljima `fileName`, `fileType` i `size` u bajtovima.

| Status | Značenje |
| --- | --- |
| `201 Created` | Predaja je primljena. Odgovor sadrži `submissionId` i `submittedAt`. |
| `200 OK` | Zamena je uspela. Odgovor sadrži `submissionId` i `submittedAt` nove verzije. |
| `400 Bad Request` | Prazna predaja ili neispravan prilog. |
| `401 Unauthorized` | Nema prijave ili nema studentskog identiteta. |
| `403 Forbidden` | Student nije aktivan član predmeta (`NotActiveMember`). |
| `404 Not Found` | Zadatak ne postoji ili student nema predaju koju bi zamenio. |
| `409 Conflict` | Zadatak nije objavljen, zatvoren je, rok je istekao, predaja već postoji ili predaja više nije važeća. Odgovor sadrži `code`. |

## Lokalna demonstracija

Uz `--DemoSubmissions=true` API učitava objavljen demo zadatak `12121212-0000-0000-0000-000000000004` na ERS izvođenju, sa rokom 31.01.2027. Demo student `aaaaaaaa-0000-0000-0000-000000000001` je aktivan član tog izvođenja.

Iz korena repozitorijuma, u prvom PowerShell terminalu:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/Api --configuration Release -- --urls http://127.0.0.1:5098 --DemoSubmissions=true
```

U drugom terminalu:

```powershell
$h = @{ 'X-Demo-UserId' = 'aaaaaaaa-0000-0000-0000-000000000001' }
$url = 'http://127.0.0.1:5098/api/assignments/12121212-0000-0000-0000-000000000004/submissions'
Invoke-RestMethod -Method Post -Uri $url -Headers $h -ContentType 'application/json' -Body '{"text":"Prva verzija"}'
Invoke-RestMethod -Uri "$url/me" -Headers $h
Invoke-RestMethod -Method Put -Uri "$url/me" -Headers $h -ContentType 'application/json' -Body '{"text":"Nova verzija","attachments":[{"fileName":"rad.pdf","fileType":"application/pdf","size":1024}]}'
Invoke-RestMethod -Uri "$url/me" -Headers $h
```

1. Prvi poziv vraća `submissionId` i `submittedAt`.
2. Pregled prikazuje „Prva verzija“.
3. Zamena vraća novi `submissionId`.
4. Pregled prikazuje „Nova verzija“ i prilog `rad.pdf`.

Student bez članstva na ERS izvođenju:

```powershell
$drugi = @{ 'X-Demo-UserId' = '12121212-0000-0000-0000-000000000002' }
Invoke-RestMethod -Method Post -Uri $url -Headers $drugi -ContentType 'application/json' -Body '{"text":"Moj rad"}'
```

Očekuj `403 Forbidden`. Memorijski podaci se gube gašenjem API-ja.

## Testovi

```powershell
dotnet build Solution.sln --configuration Release
dotnet test Solution.sln --configuration Release
dotnet test Solution.sln --configuration Release --filter 'FullyQualifiedName~SubmitWorkHandlerTests|FullyQualifiedName~ReplaceSubmissionHandlerTests|FullyQualifiedName~InMemorySubmissionRepositoryTests|FullyQualifiedName~SubmissionApiTests'
```
