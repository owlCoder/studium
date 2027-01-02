# ST-004: Izvođenja predmeta – otvaranje, prelazi stanja i arhiviranje (tim 5)

Ovaj doprinos pokriva dio ST-004 koji se odnosi na **izvođenje predmeta**: otvaranje izvođenja,
prelaze stanja i arhiviranje. Akademske godine, trajno čuvanje i ST-005 rade drugi članovi tima.
Opšti plan tima: [plan.md](plan.md).

Autor: Sara Samardžić (GitHub: samardzicSa) – PR #137, PR #186

## Poslovna pravila
- Izvođenje je jedinstveno za par (predmet, akademska godina); deaktiviran predmet ne može dobiti novo izvođenje.
- Novo izvođenje počinje u stanju **U pripremi**.
- Stanja idu samo unaprijed: **U pripremi → Aktivno → Završeno**. Vraćanje unazad i preskakanje nisu dozvoljeni.
- Arhivirati se može samo **završeno** izvođenje, i to jednom. Arhiviranje ništa ne briše, samo postavlja oznaku `IsArchived`.
- Arhivirano izvođenje se više ne može mijenjati.
- Otvaranje, promjenu stanja i arhiviranje smije da uradi samo prijavljen **administrator** (ST-002).

Pravila ne bacaju izuzetke: neispravna operacija vraća `Result.Failure("razlog")`, a izvođenje ostaje
nepromijenjeno ([ADR-0006](../adr/0006-result-umesto-izuzetaka.md), zajednički tip `src/Domain/Common/Result.cs`).

## Kod
| Fajl | Sadržaj |
| --- | --- |
| `src/Domain/Academic/CourseOffering.cs` | Entitet; `Create`, `ChangeState`, `Archive` vraćaju `Result` |
| `src/Application/Academic/CreateCourseOfferingHandler.cs` | Otvaranje izvođenja (administrator, aktivan predmet, postojeća godina, bez duplikata) |
| `src/Application/Academic/ChangeOfferingStateHandler.cs` + `ChangeOfferingStateCommand.cs` | Promjena stanja izvođenja |
| `src/Application/Academic/ArchiveCourseOfferingHandler.cs` + `ArchiveCourseOfferingCommand.cs` | Arhiviranje izvođenja |
| `src/Application/Academic/ICourseOfferingRepository.cs` | Ugovor skladišta (`TryAddAsync`, `UpdateAsync`, …) |
| `src/Infrastructure/Academic/InMemoryCourseOfferingRepository.cs` | Memorijsko skladište (upis pod `lock`-om) |
| `src/ConsoleUi/St004Demo.cs` | Demo scenario |

## Primjeri poruka
| Situacija | Poruka |
| --- | --- |
| Nedozvoljen prelaz | Prelaz iz stanja Aktivno u stanje U pripremi nije dozvoljen. Dozvoljeno je samo: U pripremi → Aktivno → Završeno. |
| Isto stanje | Izvođenje je već u stanju Aktivno. |
| Nije administrator | Samo administrator može menjati stanje izvođenja. |
| Arhiviranje aktivnog | Arhivirati se može samo završeno izvođenje. Trenutno stanje: Aktivno. |
| Ponovno arhiviranje | Izvođenje je već arhivirano. |
| Izmjena arhiviranog | Arhivirano izvođenje se ne može menjati. |

## Pokretanje
Demo (podaci u memoriji):
```bash
dotnet run --project src/ConsoleUi -- --demo-st004
```
U Visual Studio-u: `ConsoleUi` → *Properties* → *Debug* → *Command line arguments*: `--demo-st004`.

Demo prikazuje otvaranje izvođenja, aktiviranje, završavanje i arhiviranje, kao i odbijene pokušaje:
duplikat, student otvara izvođenje, vraćanje unazad, student mijenja stanje, arhiviranje aktivnog,
ponovno arhiviranje i izmjena arhiviranog izvođenja.

Testovi:
```bash
dotnet test Solution.sln --filter "FullyQualifiedName~CourseOfferingTests|FullyQualifiedName~CourseOfferingStateTests|FullyQualifiedName~CourseOfferingArchiveTests"
```
Ako `dotnet test` ne pokreće testove (starija verzija .NET SDK-a), može direktno:
```bash
.\tests\Tests\bin\Debug\net8.0\Tests.exe --filter "FullyQualifiedName~CourseOfferingTests|FullyQualifiedName~CourseOfferingStateTests|FullyQualifiedName~CourseOfferingArchiveTests"
```

## Testovi
| Fajl | Broj | Šta provjerava |
| --- | --- | --- |
| `tests/Tests/Academic/CourseOfferingTests.cs` | 12 | Otvaranje: uspjeh, duplikat, deaktiviran predmet, nepostojeća godina/predmet, uloge |
| `tests/Tests/CourseOfferingStateTests.cs` | 11 | Dozvoljeni i nedozvoljeni prelazi, isto stanje, administrator, nepostojeće izvođenje |
| `tests/Tests/Academic/CourseOfferingArchiveTests.cs` | 7 | Arhiviranje završenog, odbijanje aktivnog/u pripremi, ponovno arhiviranje, izmjena arhiviranog, administrator |

Rezultat (30 testova, 0 palo):

![Rezultati testova ST-004 izvođenja](st-004-izvodjenja-testovi.png)

## Zavisnosti od drugih dijelova
- ST-002: prijava i uloga korisnika (`UserContext`, `UserRole`) – samo administrator mijenja izvođenja
- ST-003: katalog predmeta (`ICourseReader`) – predmet mora postojati i biti aktivan
- ST-004 akademske godine: godina mora postojati
- Drugim timovima izvođenje nudi `ICourseOfferingLookup` (ST-003) i `IOfferingStateReader` (ST-006)

## Ograničenja (nije obuhvaćeno)
- Pregled i pretraga izvođenja (P4) nisu dio ovog doprinosa.
- U memorijskom skladištu `lock` važi unutar jednog procesa; trajno čuvanje (SQLite) radi drugi član tima.