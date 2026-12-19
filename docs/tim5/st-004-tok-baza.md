\# ST-004: Cijeli tok pripreme predmeta sa trajnim čuvanjem i početnim podacima (tim 5)



Kartica sprinta „Dovršavanje funkcionalnosti": \*Kao administrator, želim da sistem pri prvom pokretanju

ima početne podatke i da cijeli tok pripreme predmeta za novu godinu radi sa trajno sačuvanim podacima,

kako bih poslije ponovnog pokretanja vidio isto stanje godina, izvođenja i nastavnog osoblja.\*



Autor: Sara Samardžić (GitHub: samardzicSa), grana `feature/st-004-tok-baza-tim-5`.

Opšti plan tima: \[plan.md](plan.md). Prethodni dio (stanja i arhiviranje): \[st-004-izvodjenja.md](st-004-izvodjenja.md).



\## Šta je urađeno

\- \*\*Početni podaci\*\* (`InitialAcademicData`): pri prvom pokretanju u bazu se upisuje prošla godina

&#x20; \*\*2025/2026\*\* sa dva završena izvođenja: \*\*ERS (arhivirano)\*\* i \*\*OIB\*\*, a Petar je odgovorni nastavnik na oba.

&#x20; Ako godina 2025/2026 već postoji, ništa se ne upisuje, pa se podaci ne brišu i ne dupliraju.

&#x20; Izvođenja prolaze kroz ista pravila kao u aplikaciji (`ChangeState`, `Archive`), a ne upisuju se „na silu".

\- \*\*Cijeli tok (`--tok`) nad SQLite bazom\*\* `data/studium-tok.db` umjesto memorije: godina 2026/2027 →

&#x20; izvođenje → odgovorni nastavnik → aktiviranje → saradnici → pregled godina → spisak nastavnog osoblja.

\- Odgovorni nastavnik se dodjeljuje preko `AssignResponsibleTeacherHandler` (ST-005, Magdalena Popović),

&#x20; a na kraju se ispisuje pregled svih godina preko `GetAcademicYearOverviewHandler` (Nikola Gligić).

\- \*\*Ponovno pokretanje:\*\* ako godina 2026/2027 već postoji, tok se ne ponavlja; pokušaj ponovnog otvaranja

&#x20; godine je odbijen, a pregled i spisak osoblja su isti kao poslije prvog pokretanja (i arhivirano izvođenje).

\- Korisnici pripadaju ST-001/002 i ne čuvaju se u našoj bazi; demo ih pravi pri svakom pokretanju

&#x20; sa istim identifikatorima, pa se imena i poslije ponovnog pokretanja tačno prikazuju.

\- Bez izuzetaka: sve greške idu kroz `Result` (\[ADR-0006](../adr/0006-result-umesto-izuzetaka.md)).



\## Kod

| Fajl | Izmjena |

| --- | --- |

| `src/Infrastructure/Demo/InitialAcademicData.cs` | Novo: početni podaci (`SeedAsync`) i korisnici sa stalnim Id-jem (`CreateUsers`) |

| `src/ConsoleUi/FullFlowDemo.cs` | SQLite umjesto memorije, početni podaci, dodjela preko handlera, pregled godina, putanja do baze kao parametar |

| `tests/Tests/Persistence/InitialAcademicDataTests.cs` | Novo: 7 testova za početne podatke |

| `tests/Tests/Academic/FullFlowDemoSmokeTests.cs` | Privremena baza po testu; prvo i ponovno pokretanje |



\## Odbijeni koraci u demou

| Korak | Poruka |

| --- | --- |

| Nastavnik sam sebe dodjeljuje kao odgovornog | Samo administrator može dodijeliti ili zamijeniti odgovornog nastavnika. |

| Arhiviranje aktivnog izvođenja | Arhivirati se može samo završeno izvođenje. Trenutno stanje: Aktivno. |

| Asistent dodaje saradnika | Samo odgovorni nastavnik ovog izvođenja može dodavati saradnike. |

| Ista osoba dodata ponovo | Korisnik je već angažovan na ovom izvođenju kao asistent. |

| Odgovorni uklanja sebe | Aktivno izvođenje mora imati bar jednog odgovornog nastavnika. |

| Nastavnik traži pregled godine | Samo administrator može videti pregled akademske godine. |

| Ponovno otvaranje godine (drugo pokretanje) | Akademska godina '2026/2027' već postoji. |



\## Pokretanje

Iz korijena repozitorijuma (folder gdje je `Solution.sln`), \*\*dva puta zaredom\*\*:

```bash

dotnet run --project src/ConsoleUi -- --tok

```

Prvo pokretanje upisuje početne podatke i prolazi cijeli tok; drugo čita iste podatke iz baze.

Za novi početak obriši fajl `data/studium-tok.db` (folder `data/` je u `.gitignore`).



Testovi ovog dijela:

```bash

dotnet test tests/Tests/Tests.csproj --filter "FullyQualifiedName\~InitialAcademicDataTests|FullyQualifiedName\~FullFlowDemoSmokeTests"

```

Rezultat: 9 testova, 0 palo. Svi testovi u rješenju: 2103 ukupno, 0 palo

(3 testa su označena kao `\[Explicit]` i ne pokreću se u običnom pokretanju).



\## Testovi

| Test | Vrsta | Šta provjerava |

| --- | --- | --- |

| `Seed\_EmptyDatabase\_AddsYearOfferingsAndResponsibleTeacher` | pozitivan | Prazna baza dobija godinu, 2 završena izvođenja i odgovornog |

| `Seed\_CalledAgainAfterRestart\_DoesNotDuplicate` | pozitivan | Drugi poziv poslije ponovnog otvaranja baze ništa ne duplira |

| `Seed\_AfterRestart\_KeepsArchivedAndCompletedStates` | pozitivan | Arhivirano i završeno stanje ostaju poslije ponovnog otvaranja |

| `CreateUsers\_ReturnsSameUsersOnEveryCall` | pozitivan | Isti korisnici i isti Id pri svakom pokretanju |

| `Seed\_WhenYearLabelAlreadyExists\_DoesNotOverwriteExistingData` | negativan | Ručno otvorena godina 2025/2026 se ne pregazi |

| `ChangeState\_SeededArchivedOffering\_IsRejected\_AndStaysArchivedAfterRestart` | negativan | Arhivirano izvođenje se ne može mijenjati, ni poslije ponovnog otvaranja |

| `AssignResponsible\_OnSeededCompletedOffering\_IsRejectedWithExplanation` | negativan | Na završenom izvođenju odgovorni se ne može dodijeliti |

| `Demo\_FirstRun\_SeedsData\_RunsWholeFlow\_AndRejectsInvalidSteps` | smoke | Prvo pokretanje: cijeli tok i 6 odbijenih koraka |

| `Demo\_SecondRun\_KeepsSameState\_AndDoesNotDuplicate` | smoke | Drugo pokretanje: isti pregled i spisak, ništa nije upisano ponovo |



\## Ograničenja

\- Korisnici se ne čuvaju u bazi (to je ST-001/002); demo koristi sintetičke korisnike.

\- Početni podaci služe za demonstraciju; provjera postojanja ide po oznaci godine 2025/2026.

