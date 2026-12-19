# ST-005: Usklađeno uklanjanje nastavnog osoblja (saradnici)

Autor: Iva Vukanović, tim 5. Ovaj dokument opisuje pravila uklanjanja odgovornog nastavnika i saradnika
na izvođenju. Pravila za odgovornog nastavnika (`ResponsibleTeacherRules`) piše Magdalena Popović; moj deo
ih samo poziva, da korisnik za istu radnju dobije isti ishod i isto objašnjenje u svim delovima sistema.

## Ko koga uklanja

| Ko uklanja | Koga uklanja | Ishod |
|---|---|---|
| Odgovorni nastavnik izvođenja | nastavnika ili asistenta | uklonjen |
| Odgovorni nastavnik izvođenja | sebe, a jedini je odgovorni | odbijeno, objašnjenje iz `ResponsibleTeacherMessages` |
| Odgovorni nastavnik izvođenja | drugog odgovornog nastavnika | odbijeno: „Odgovornog nastavnika uklanja samo administrator." |
| Administrator | odgovornog nastavnika, ako postoji još jedan odgovorni | uklonjen |
| Administrator | jedinog odgovornog nastavnika | odbijeno, objašnjenje iz `ResponsibleTeacherMessages` |
| Administrator | nastavnika ili asistenta | odbijeno: saradnike uklanja odgovorni nastavnik |
| Neko ko nije osoblje izvođenja | bilo koga | odbijeno |

Uklonjeni zapis se ne briše. Ostaje sačuvan sa podacima ko ga je uklonio (`RemovedBy`) i kada (`RemovedAt`),
i to ostaje tako i posle ponovnog pokretanja (SQLite).

## Dijagram toka uklanjanja

![Dijagram toka uklanjanja osoblja](st-005-uklanjanje-tok.png)

Greške se vraćaju kroz zajednički `Result`, bez izuzetaka i bez `null`.

## Provera administratora

`ITeachingStaffQueries.IsAdministratorAsync(userId)` proverava da je nalog aktivan i da ima ulogu administratora.
Konstruktor handlera se zbog toga nije menjao.

## Testovi

Klasa `CollaboratorTests`: 26 NUnit testova (uspešni i odbijeni slučajevi). Za ovaj deo su dodati:
- `Responsible_teacher_cannot_remove_self_while_only_responsible`
- `Administrator_cannot_remove_the_only_responsible_teacher`
- `Administrator_removes_responsible_teacher_when_another_exists`
- `Responsible_teacher_cannot_remove_another_responsible_teacher`

Poruke se u testovima upoređuju sa `ResponsibleTeacherMessages.Explain(...)`, pa se test ne slaže sa pogrešnim tekstom.

## Demo i pokretanje

Demo sa SQLite bazom (privremena baza, sintetički podaci): uklanjanje, odbijeni slučajevi, ponovno otvaranje baze.

```
dotnet run --project src/ConsoleUi -- st-005-uklanjanje
```

U Visual Studiju: ConsoleUi → Properties → Debug → Command line arguments: `st-005-uklanjanje`, pa Ctrl+F5.
Testovi: Test Explorer, filter `Class:CollaboratorTests`, Run (očekuje se 26 uspešnih).