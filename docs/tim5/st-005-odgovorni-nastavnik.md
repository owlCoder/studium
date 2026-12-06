# ST-005: Odgovorni nastavnik (tim 5)

Ovaj doprinos pokriva dio **„Odgovorni nastavnik"** zahtjeva ST-005: poslovna pravila za dodjelu i uklanjanje
odgovornog nastavnika. Dodavanje i uklanjanje saradnika (nastavnika i asistenata) i pregled spiska su u
`src/Application/Staff/` (PR #145). Opšti plan tima: [plan.md](plan.md).

## Model
Ne uvodi se poseban model angažovanja. Koristi se zajednički `TeachingAssignment` iz `src/Domain/Staff/`
(uloga `Responsibility`, uklanjanje preko `TeachingAssignmentService.Remove`), koji koriste i ST-007 i saradnici.
ST-005 dodaje samo pravila nad tim modelom, bez izmjena u postojećim fajlovima.

## Poslovna pravila
- Aktivno izvođenje mora imati najmanje jednog odgovornog nastavnika.
- Odgovorni nastavnik ne može ukloniti sebe dok nije određen drugi odgovorni.
- Računaju se samo aktivna angažovanja (`IsActive`): uklanjanje ne briše zapis, nego upisuje ko ga je i kada uklonio
  (`RemovedBy`, `RemovedAt`), pa autorstvo ranijih zapisa ostaje očuvano.
- Projektna odluka tima (nije eksplicitno u specifikaciji): ista osoba ne može imati dva aktivna angažovanja na istom izvođenju.

Pravila ne bacaju izuzetke: neispravna operacija vraća `Result.Failure(kod)` sa kodom iz `ResponsibleTeacherErrorCodes`
([ADR-0006](../adr/0006-result-umesto-izuzetaka.md), zajednički tip `src/Domain/Common/Result.cs`).

| Kod | Kada |
| --- | --- |
| `CannotRemoveSelf` | odgovorni nastavnik pokušava da ukloni sebe, a jedini je odgovorni na aktivnom izvođenju |
| `LastResponsibleTeacher` | neko drugi (npr. administrator) uklanja posljednjeg aktivnog odgovornog na aktivnom izvođenju |
| `AlreadyAssignedToOffering` | korisnik je već aktivno angažovan na tom izvođenju |
| `AssignmentNotActive` | angažovanje je već uklonjeno |
| `AssignmentsRequired`, `AssignmentRequired` | ulazni podaci nisu zadati |

## Objašnjenje korisniku
Kada uklanjanje nije dozvoljeno, korisnik ne dobija tehnički kod nego objašnjenje šta se desilo i šta treba da uradi.
Domen vraća samo kod; `ResponsibleTeacherMessages.Explain(kod)` u `src/Application/Staff/` pretvara ga u tekst,
pa ga svaki ulaz (konzola, API, web) prikazuje isto. Pravilo `CheckRemoval(..., requestedBy)` zna ko traži uklanjanje,
pa odgovorni koji uklanja sebe dobija poruku upućenu njemu:

> Ne možete ukloniti sebe jer ste jedini odgovorni nastavnik na ovom aktivnom izvođenju. Zamolite administratora
> da prvo dodijeli drugog odgovornog nastavnika, a zatim ponovo pokušajte.

## Kod
| Fajl | Sadržaj |
| --- | --- |
| `src/Domain/Staff/ResponsibleTeacherRules.cs` | `CheckAssignment` (duplikat) i `CheckRemoval` (bar jedan odgovorni) |
| `src/Domain/Staff/ResponsibleTeacherErrorCodes.cs` | Kodovi grešaka ovih pravila |
| `src/Application/Staff/ResponsibleTeacherMessages.cs` | Objašnjenje za korisnika za svaki kod |
| `src/ConsoleUi/Scenarios/St005Scenario.cs` | Demo scenario |
| `tests/Tests/Domain/Staff/ResponsibleTeacherRulesTests.cs` | NUnit testovi pravila (pozitivni i negativni) |
| `tests/Tests/Application/Staff/ResponsibleTeacherMessagesTests.cs` | NUnit testovi objašnjenja |

## Pokretanje
```bash
dotnet test Solution.sln
dotnet run --project src/ConsoleUi -- st-005
```

Demo (sintetički podaci u memoriji) prikazuje: dodjelu odgovornog i asistenta, odbijen pokušaj da odgovorni ukloni sebe,
objašnjenje šta treba da uradi, odbijen pokušaj administratora da ukloni posljednjeg odgovornog, odbijen duplikat, dodjelu drugog odgovornog, uspješno uklanjanje i spisak u kome uklonjen zapis ostaje sačuvan,
sa podatkom ko ga je uklonio.

## Rezultati testova
Pokrenuto `dotnet test Solution.sln` (5.12.2026.): ukupno 1547, neuspješnih 0, preskočena 3 (testovi drugih timova). Ispod je i ispis demoa `dotnet run --project src/ConsoleUi -- st-005`.

![Rezultati testova ST-005](st-005-rezultati-testova.png)

## Dijagrami
- [Dijagram arhitekture](st-005-dijagram-arhitekture.jpeg)
- [Dijagram toka podataka (DFD)](st-005-dijagram-toka-podataka.jpeg)

## Zavisnosti od drugih dijelova
- ST-001: korisnički nalozi (aktivan nalog odgovarajuće uloge)
- ST-002: prijava i provjera ovlašćenja (samo administrator dodjeljuje i uklanja odgovornog)
- ST-004: izvođenja predmeta (stanje izvođenja)
- ST-005 saradnici (PR #145): dodavanje i uklanjanje nastavnika i asistenata nad istim modelom

## Ograničenja (nije obuhvaćeno)
- Demo radi u memoriji i ulogu zadaje ručno; provjera prijave i ovlašćenja zavisi od ST-002.
- Nema `Application` slučaja upotrebe za dodjelu odgovornog nastavnika; pravila su spremna da ih takav handler pozove.
