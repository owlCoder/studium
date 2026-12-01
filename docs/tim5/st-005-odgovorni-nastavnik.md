# ST-005: Odgovorni nastavnik (tim 5)

Ovaj doprinos pokriva dio **„Odgovorni nastavnik"** zahtjeva ST-005. Dodavanje i uklanjanje saradnika
i pregled spiska rade drugi članovi tima (priča „ST-005: Saradnici na predmetu"). Opšti plan tima: [plan.md](plan.md).

## Poslovna pravila
- Aktivno izvođenje mora imati najmanje jednog odgovornog nastavnika.
- Odgovorni nastavnik ne može ukloniti sebe dok nije određen drugi odgovorni.
- Prekid angažovanja ne briše zapis, nego postavlja `KrajUtc`, pa autorstvo ranijih zapisa ostaje očuvano.
- Projektna odluka tima (nije eksplicitno u specifikaciji): ista osoba ne može imati dva aktivna angažovanja na istom izvođenju.

Pravila ne bacaju izuzetke: neispravna operacija vraća `Result.Failure("razlog")`, a stanje ostaje nepromijenjeno
(odluka tima ADR-0005 „Result umesto izuzetaka" iz PR #135; zajednički tip `src/Domain/Common/Result.cs`).

## Kod
| Fajl | Sadržaj |
| --- | --- |
| `src/Domain/Courses/UlogaNaPredmetu.cs` | Uloge: OdgovorniNastavnik, Nastavnik, Asistent |
| `src/Domain/Courses/AngazovanjeNastavnika.cs` | Entitet; `Kreiraj` vraća `Result<AngazovanjeNastavnika>`, `Prekini` vraća `Result` |
| `src/Domain/Courses/OdgovorniNastavnikPravila.cs` | `ProveriDodjelu` (duplikat) i `ProveriPrekid` (bar jedan odgovorni) |
| `src/ConsoleUi/Scenarios/St005Scenario.cs` | Demo scenario |
| `tests/Tests/AngazovanjeNastavnikaTests.cs` | NUnit testovi (pozitivni i negativni) |

## Pokretanje
```bash
dotnet test Solution.sln --filter "FullyQualifiedName~AngazovanjeNastavnikaTests"
dotnet run --project src/ConsoleUi -- st-005
```

Demo (sintetički podaci u memoriji) prikazuje: dodjelu odgovornog i asistenta, odbijen pokušaj da odgovorni ukloni sebe,
odbijen duplikat, dodjelu drugog odgovornog, uspješan prekid i spisak u kome prekinut zapis ostaje sačuvan.

## Dijagrami
- [Dijagram arhitekture](st-005-dijagram-arhitekture.jpeg)
- [Dijagram toka podataka (DFD)](st-005-dijagram-toka-podataka.jpeg)

Dijagrami prikazuju ciljno stanje cijelog ST-005 (uključujući saradnike).

## Zavisnosti od drugih dijelova
- ST-001: korisnički nalozi (aktivan nalog odgovarajuće uloge)
- ST-002: prijava i provjera ovlašćenja (samo administrator dodjeljuje odgovornog)
- ST-004: izvođenja predmeta (stanje izvođenja)

## Ograničenja (nije obuhvaćeno)
- Demo radi u memoriji i ulogu zadaje ručno; provjera prijave i ovlašćenja zavisi od ST-002.
- Nema trajnog čuvanja ni `Application` slučaja upotrebe; usklađuje se sa pričom „ST-004: Domen i baza".
- Dodavanje i uklanjanje saradnika i spisak: priča „ST-005: Saradnici na predmetu".
