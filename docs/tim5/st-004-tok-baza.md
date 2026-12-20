# ST-004: Cijeli tok pripreme predmeta sa trajnim čuvanjem i početnim podacima (tim 5)

Kartica sprinta „Dovršavanje funkcionalnosti": *Kao administrator, želim da sistem pri prvom pokretanju
ima početne podatke i da cijeli tok pripreme predmeta za novu godinu radi sa trajno sačuvanim podacima,
kako bih poslije ponovnog pokretanja vidio isto stanje godina, izvođenja i nastavnog osoblja.*

Autor: Sara Samardžić (GitHub: samardzicSa), grana `feature/st-004-tok-baza-tim-5`.
Opšti plan tima: [plan.md](plan.md). Prethodni dio (stanja i arhiviranje): [st-004-izvodjenja.md](st-004-izvodjenja.md).

## Šta je urađeno
- **Početni podaci** (`InitialAcademicData`): pri prvom pokretanju u bazu se upisuje prošla godina
  **2025/2026** sa dva završena izvođenja: **ERS (arhivirano)** i **OIB**, a Petar je odgovorni nastavnik na oba.
  Ako godina 2025/2026 već postoji, ništa se ne upisuje, pa se podaci ne brišu i ne dupliraju.
  Izvođenja prolaze kroz ista pravila kao u aplikaciji (`ChangeState`, `Archive`), a ne upisuju se „na silu".
- **Cijeli tok (`--tok`) nad SQLite bazom** `data/studium-tok.db` umjesto memorije: godina 2026/2027 →
  izvođenje → odgovorni nastavnik → aktiviranje → saradnici → pregled godina → spisak nastavnog osoblja.
- Odgovorni nastavnik se dodjeljuje preko `AssignResponsibleTeacherHandler` (ST-005, Magdalena Popović),
  a na kraju se ispisuje pregled svih godina preko `GetAcademicYearOverviewHandler` (Nikola Gligić).
- **Ponovno pokretanje:** ako godina 2026/2027 već postoji, tok se ne ponavlja; pokušaj ponovnog otvaranja
  godine je odbijen, a pregled i spisak osoblja su isti kao poslije prvog pokretanja (i arhivirano izvođenje).
- Korisnici pripadaju ST-001/002 i ne čuvaju se u našoj bazi; demo ih pravi pri svakom pokretanju
  sa istim identifikatorima, pa se imena i poslije ponovnog pokretanja tačno prikazuju.
- Uklanjanje osoblja ide preko `RemoveCollaboratorHandler` (ST-005, Iva Vukanović), pa odgovorni nastavnik koji
  pokušava da ukloni sebe dobija istu poruku kao u ostatku sistema (`ResponsibleTeacherMessages`).
- Bez izuzetaka: sve greške idu kroz `Result` ([ADR-0006](../adr/0006-result-umesto-izuzetaka.md)).
- Bez `null` vrednosti: umjesto operatora `!` koristi se provjera tipa (`result.Value is SqliteStore store`),
  umjesto `First`/`FirstOrDefault` lista (`Where(...).ToArray()` i provjera da nije prazna), a testovi stanje
  izvođenja čitaju preko `IOfferingStatusReader.ListStatusesAsync` i korisnike preko `ListByIdAsync`.

## Kod
| Fajl | Izmjena |
| --- | --- |
| `src/Infrastructure/Demo/InitialAcademicData.cs` | Novo: početni podaci (`SeedAsync`) i korisnici sa stalnim Id-jem (`CreateUsers`) |
| `src/ConsoleUi/FullFlowDemo.cs` | SQLite umjesto memorije, početni podaci, dodjela i uklanjanje preko handlera, pregled godina, putanja do baze kao parametar |
| `tests/Tests/Persistence/InitialAcademicDataTests.cs` | Novo: 7 testova za početne podatke |
| `tests/Tests/Academic/FullFlowDemoSmokeTests.cs` | Privremena baza po testu; prvo i ponovno pokretanje |

## Odbijeni koraci u demou
| Korak | Poruka |
| --- | --- |
| Nastavnik sam sebe dodjeljuje kao odgovornog | Samo administrator može dodeliti ili zameniti odgovornog nastavnika. |
| Arhiviranje aktivnog izvođenja | Arhivirati se može samo završeno izvođenje. Trenutno stanje: Aktivno. |
| Asistent dodaje saradnika | Samo odgovorni nastavnik ovog izvođenja može dodavati saradnike. |
| Ista osoba dodata ponovo | Korisnik je već angažovan na ovom izvođenju kao asistent. |
| Odgovorni uklanja sebe | Ne možete ukloniti sebe jer ste jedini odgovorni nastavnik na ovom aktivnom izvođenju. Zamolite administratora da prvo dodeli drugog odgovornog nastavnika, a zatim ponovo pokušajte. |
| Nastavnik traži pregled godine | Samo administrator može videti pregled akademske godine. |
| Ponovno otvaranje godine (drugo pokretanje) | Akademska godina '2026/2027' već postoji. |

## Pokretanje
Iz korijena repozitorijuma (folder gdje je `Solution.sln`), **dva puta zaredom**:
```bash
dotnet run --project src/ConsoleUi -- --tok
```
Prvo pokretanje upisuje početne podatke i prolazi cijeli tok; drugo čita iste podatke iz baze.
Za novi početak obriši fajl `data/studium-tok.db` (folder `data/` je u `.gitignore`).

Testovi ovog dijela:
```bash
dotnet test tests/Tests/Tests.csproj --filter "FullyQualifiedName~InitialAcademicDataTests|FullyQualifiedName~FullFlowDemoSmokeTests"
```
Rezultat: 9 testova, 0 palo. Svi testovi u rješenju (`dotnet test Solution.sln --configuration Release`):
2445 ukupno, 0 palo (3 testa su označena kao `[Explicit]` i ne pokreću se u običnom pokretanju).

## Testovi
| Test | Vrsta | Šta provjerava |
| --- | --- | --- |
| `Seed_EmptyDatabase_AddsYearOfferingsAndResponsibleTeacher` | pozitivan | Prazna baza dobija godinu, 2 završena izvođenja i odgovornog |
| `Seed_CalledAgainAfterRestart_DoesNotDuplicate` | pozitivan | Drugi poziv poslije ponovnog otvaranja baze ništa ne duplira |
| `Seed_AfterRestart_KeepsArchivedAndCompletedStates` | pozitivan | Arhivirano i završeno stanje ostaju poslije ponovnog otvaranja |
| `CreateUsers_ReturnsSameUsersOnEveryCall` | pozitivan | Isti korisnici i isti Id pri svakom pokretanju |
| `Seed_WhenYearLabelAlreadyExists_DoesNotOverwriteExistingData` | negativan | Ručno otvorena godina 2025/2026 se ne pregazi |
| `ChangeState_SeededArchivedOffering_IsRejected_AndStaysArchivedAfterRestart` | negativan | Arhivirano izvođenje se ne može mijenjati, ni poslije ponovnog otvaranja |
| `AssignResponsible_OnSeededCompletedOffering_IsRejectedWithExplanation` | negativan | Na završenom izvođenju odgovorni se ne može dodijeliti |
| `Demo_FirstRun_SeedsData_RunsWholeFlow_AndRejectsInvalidSteps` | smoke | Prvo pokretanje: cijeli tok i 6 odbijenih koraka |
| `Demo_SecondRun_KeepsSameState_AndDoesNotDuplicate` | smoke | Drugo pokretanje: isti pregled i spisak, ništa nije upisano ponovo |

## Ograničenja
- Korisnici se ne čuvaju u bazi (to je ST-001/002); demo koristi sintetičke korisnike.
- Početni podaci služe za demonstraciju; provjera postojanja ide po oznaci godine 2025/2026.
- `SeedAsync` upisuje godinu, izvođenja i odgovornog nastavnika jedno za drugim, a ne u jednoj transakciji.
  Ako bi upis pukao na pola, sljedeće pokretanje bi vidjelo godinu i preskočilo ostatak. Za demo to nije problem
  (napomena iz pregleda PR-a #253).