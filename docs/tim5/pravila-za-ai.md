# Pravila za rad uz AI (tim 5)

Ovaj dokument je za AI asistenta (Claude, ChatGPT i slično) koji pomaže na kodu tima 5 (ST-004 i ST-005). Na početku rada asistentu se pošalje ovaj fajl. Svako pravilo se može proveriti, a kod koji ih ne poštuje se ne spaja.

## 1. Pravila

| # | Pravilo | Kako se proverava |
|---|---------|-------------------|
| 1 | Bez izuzetaka: u kodu tima nema `throw`, `ThrowIf...`, `try` ni `catch`. Očekivane greške se vraćaju kroz `Result` / `Result<T>` (ADR-0006). | Automatski: `Tim5ConventionsTests`. Test traži i te reči u komentarima, pa se ne pišu ni tamo. |
| 2 | Bez `null`: ne piše se `null`, `is null` ni `== null`, a metoda ne vraća `T?` za „nema podatka". Umesto toga vraća se lista (prazna ako nema ničega) ili `Result`. | Za sada pregledom koda. Automatsku proveru dodaje Stefan. |
| 3 | Slojevi: Domain ne zavisi ni od čega, Application samo od Domain. Infrastructure, Api i ConsoleUi smeju da zavise samo ka unutra. | Automatski: `Tim5ConventionsTests` (`using` linije i `.csproj` reference). |
| 4 | SOLID: zavisi se od interfejsa, a ne od konkretne klase (npr. `ITeachingAssignmentRepository`). Jedan handler radi jednu radnju. | Pregled koda (review). |
| 5 | Testovi uz svaku radnju: NUnit, folder `tests/Tests`, za uspeh i za svaki neuspešan slučaj. | `dotnet test` i review. |
| 6 | Grana se zove `feature/<kratak-opis>-tim-5` i pravi se iz najnovijeg `main`. | Review. |
| 7 | Poruke korisniku su na srpskom (ekavica). | Review. |

## 2. Šta AI ne sme sam da menja

- Tuđe registracije u `src/Api/Program.cs`. Dodaju se samo naši redovi.
- Fajlove drugih timova i zajedničke klase (`Result`, `Result<T>`, zajedničke interfejse) bez dogovora sa timom.
- `tests/Tests/Architecture/Tim5ConventionsTests.cs` i GitHub proveru u `.github`. Ako provera padne, menja se kod, a ne pravilo.
- Timske dijagrame u `docs/tim5` i tuđe AI dokumente.
- Ne komituje i ne spaja ništa umesto člana tima, i ne piše u AI dokumentu ono što se nije desilo.

## 3. Kako proveravamo predlog AI-ja

1. Pročitam svaki red i znam da ga objasnim. Ono što ne razumem ne ide u kod.
2. **Build → Rebuild Solution**: 0 grešaka.
3. Test Explorer, svi testovi prolaze, uključujući `Tim5ConventionsTests`.
4. Pretraga cele solucije (Ctrl+Shift+F, cela reč) za `null` i `throw` u svojim fajlovima.
5. Pull request: GitHub ponovo pokreće build i testove.
6. Jedno odobrenje od člana drugog tima. Novi commit briše odobrenje, pa se review traži tek kad je sve gotovo.

## 4. Primer upotrebe na stvarnoj izmeni

Izmena je rađena u `RemoveCollaboratorHandler`. AI je predložio da se poruka „Odgovornog nastavnika uklanja samo administrator." ne piše ručno, nego da se uzme postojeća zajednička poruka: `ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.OnlyAdministratorRemoves)`.

Šta je provereno i šta je ispravljeno:

- Konstanta `OnlyAdministratorRemoves` stvarno postoji u `ResponsibleTeacherErrorCodes` (provereno preko Go To Definition), znači AI je nije izmislio.
- Rebuild Solution je prošao bez grešaka.
- `CollaboratorTests` su prošli. Stari test je proveravao samo deo poruke (`Does.Contain("samo administrator")`), pa sam ga pooštrila da proverava celu poruku: `Is.EqualTo(ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.OnlyAdministratorRemoves))`. Tekst poruke je isti pre i posle izmene, pa test ne razlikuje staru i novu verziju koda. Prednost je to što poruka u testu i u kodu sada dolazi iz istog izvora.
- `Tim5ConventionsTests` (3 testa) su prošli.
- Pretragom cele solucije nema reči `null` ni `throw` u izmenjenim fajlovima.

Zaključak: predlog AI-ja je bio ispravan, ali sam ga proveravala korak po korak, a test sam ja pooštrila.