# ST-005: Odgovorni nastavnik (tim 5)

Ovaj doprinos pokriva dio **„Odgovorni nastavnik"** zahtjeva ST-005: poslovna pravila za dodjelu i uklanjanje
odgovornog nastavnika. Dodavanje i uklanjanje saradnika (nastavnika i asistenata) i pregled spiska su u
`src/Application/Staff/` (PR #145). Opšti plan tima: [plan.md](plan.md).

## Model
Ne uvodi se poseban model angažovanja. Koristi se zajednički `TeachingAssignment` iz `src/Domain/Staff/`
(uloga `Responsibility`, uklanjanje preko `TeachingAssignmentService.Remove`), koji koriste i ST-007 i saradnici.
ST-005 dodaje pravila i slučajeve upotrebe nad tim modelom, i metodu `ReplaceAsync` u zajednički
`ITeachingAssignmentRepository`.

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
| `AssignmentRequired` | korisnik nema aktivno angažovanje na tom izvođenju |
| `OnlyAdministratorRemoves` | neko ko nije administrator pokušava da ukloni odgovornog nastavnika |

## Objašnjenje korisniku
Kada uklanjanje nije dozvoljeno, korisnik ne dobija tehnički kod nego objašnjenje šta se desilo i šta treba da uradi.
Domen vraća samo kod; `ResponsibleTeacherMessages.Explain(kod)` u `src/Application/Staff/` pretvara ga u tekst,
pa ga svaki ulaz (konzola, API, web) prikazuje isto. Pravilo `CheckRemoval(..., requestedBy)` zna ko traži uklanjanje,
pa odgovorni koji uklanja sebe dobija poruku upućenu njemu:

> Ne možete ukloniti sebe jer ste jedini odgovorni nastavnik na ovom aktivnom izvođenju. Zamolite administratora
> da prvo dodeli drugog odgovornog nastavnika, a zatim ponovo pokušajte.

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

## Dodjela i zamjena odgovornog nastavnika
Dodjelu i zamjenu može uraditi samo prijavljen administrator. Završeno ili arhivirano izvođenje ne prima izmjene.

| Novi odgovorni je | Šta se desi pri zamjeni |
| --- | --- |
| nastavnik na tom izvođenju | unapređuje se (`PromoteToResponsible`), bez drugog zapisa |
| nastavnik koji nije na izvođenju | dodaje se kao odgovorni |
| već odgovorni na tom izvođenju | odbijeno (`AlreadyResponsible`) |
| asistent, student ili deaktiviran nalog | odbijeno (`UserNotTeacher`, `UserInactive`) |

Zamjena je promjena uloge, pa pravilo „već je angažovan, prvo ga ukloni“ važi samo za dodjelu (odluka tima).

`ReplaceAsync` uklanja starog i upisuje novog odgovornog u jednoj transakciji: uspiju oba upisa ili nijedan,
pa izvođenje ni u jednom trenutku ne ostaje bez odgovornog. Stari zapis ostaje sa `RemovedBy` i `RemovedAt`.

| Fajl | Sadržaj |
| --- | --- |
| `src/Application/Staff/AssignResponsibleTeacherHandler.cs` | Dodjela |
| `src/Application/Staff/ReplaceResponsibleTeacherHandler.cs` | Zamjena |
| `src/Infrastructure/Persistance/SqliteTeachingAssignmentRepository.cs` | `ReplaceAsync`, trajno čuvanje |
| `src/ConsoleUi/Scenarios/St005ReplacementScenario.cs` | Demo sa SQLite bazom |
| `tests/Tests/Staff/AssignResponsibleTeacherTests.cs` | Testovi dodjele |
| `tests/Tests/Staff/ReplaceResponsibleTeacherTests.cs` | Testovi zamjene |
| `tests/Tests/Persistence/SqlitePersistenceTests.cs` | Zamjena poslije ponovnog pokretanja i poništavanje |

Demo: `dotnet run --project src/ConsoleUi -- st-005-zamjena`

![Demo dodjele i zamjene](st-005-zamjena-demo.png)

Svi testovi projekta, 17.12.2026.: 2065 uspješnih, 0 neuspješnih.

## Nastavno osoblje iz korisničkih naloga
Odgovorni nastavnik i saradnici biraju se iz stvarnih korisničkih naloga (ST-001), a ne iz privremenog spiska.
`UserAccountDirectory` (`src/Infrastructure/Staff`) implementira `IUserDirectory` preko `IUserRepository`:
nalog prevodi u `UserInfo` (ime, uloga, aktivan ili ne). Nepostojeći nalog daje praznu listu, bez null vrednosti.

| Uloga naloga (ST-001) | Uloga u ST-005 |
| --- | --- |
| `Administrator` | `Administrator` |
| `Nastavnik` | `Teacher` |
| `Asistent` | `Assistant` |
| `Student` | `Student` |

Deaktiviran nalog, nalog koji nije nastavnik i nepostojeći nalog ne mogu biti dodeljeni, uz jasnu poruku.
Ta pravila su u handlerima; `UserAccountDirectory` im samo daje tačne podatke o nalogu.

Registracija u `src/Api/Program.cs`: `IUserDirectory` → `UserAccountDirectory`.
Testovi: `tests/Tests/Staff/UserAccountDirectoryTests.cs`. Demo: `dotnet run --project src/ConsoleUi -- st-005-zamjena`

![Demo sa korisničkim nalozima](st-005-osoblje-iz-naloga-demo.png)

Svi testovi projekta, 28.12.2026.: 2513 uspješnih, 0 neuspješnih.

## Dijagrami

- [Dijagram arhitekture](st-005-arhitektura.png) ([izvor](st-005-arhitektura.drawio))
- [Dijagram toka podataka (DFD)](st-005-tok-podataka.png) ([izvor](st-005-tok-podataka.drawio))

## Zavisnosti od drugih dijelova
- ST-001: korisnički nalozi (aktivan nalog odgovarajuće uloge)
- ST-002: prijava i provjera ovlašćenja (samo administrator dodjeljuje i uklanja odgovornog)
- ST-004: izvođenja predmeta (stanje izvođenja)
- ST-005 saradnici (PR #145): dodavanje i uklanjanje nastavnika i asistenata nad istim modelom

## Ograničenja (nije obuhvaćeno)
- Demo `st-005` radi u memoriji; `st-005-zamjena` koristi SQLite.
- Dodjela i zamjena nisu povezane sa `Api`. Handleri provjeravaju ulogu administratora, ali se prijavljeni korisnik u demou zadaje ručno.
- `IUserDirectory` još ima staru metodu `GetByIdAsync` (vraća `UserInfo?`), jer je koristi pregled akademske godine; izbacuje se kad se on prebaci na `ListByIdAsync`.
- Demo scenariji `--demo-st005` i `st-005-uklanjanje` (saradnici) i početni podaci i dalje koriste `InMemoryUserDirectory`.
