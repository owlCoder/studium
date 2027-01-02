# Upotreba alata vještačke inteligencije – ST-005 odgovorni nastavnik (Magdalena Popović, tim 5)

## Alat
ChatGPT (OpenAI) je napravio prve verzije dijagrama arhitekture i toka podataka (KT1 i KT2). Nove verzije sa
dodjelom i zamjenom napravio je Claude, zajedno sa `.drawio` izvorima, i sačuvao ih u `docs/tim5`. Pregledala sam ih prije commita.

Claude (Anthropic), korišćen kao asistent u razgovoru tokom cijelog rada na ST-005: za KT1, KT2 i sprint
„Dovršavanje funkcionalnosti“ (8.12. – 21.12.2026.). U posljednjem sprintu imao je pristup lokalnom repozitorijumu
za čitanje i provjeru. Ostale izmjene sam unosila i commitovala sama u Visual Studiju.

## Za šta je AI korišćen

**KT1 i KT2 (pravila za odgovornog nastavnika)**
- Objašnjenje zahtjeva ST-005 i plan rada po koracima.
- Pomoć oko koda i testova za pravila odgovornog nastavnika (`ResponsibleTeacherRules`), poruka korisniku i demoa `st-005`.
- Pomoć oko prelaska sa izuzetaka na zajednički `Result` i na zajednički model `TeachingAssignment`.
- Pomoć oko dokumentacije i Gita (grane, commitovi, Pull Request).

**Sprint „Dovršavanje funkcionalnosti“ (dodjela i zamjena)**
- Predlog koda: kodovi grešaka i poruke, `AssignResponsibleTeacherHandler`, `ReplaceResponsibleTeacherHandler`,
  `ReplaceAsync` (u memoriji i SQLite transakcija) i demo `st-005-zamjena`.
- Predlog testova: pozitivni i negativni slučajevi, čuvanje poslije ponovnog pokretanja, poništavanje transakcije.
- Predlog izmjena kojima je iz pravila, handlera, demoa i testova uklonjen `null` (pretraga preko listi), i poruke na ekavici.
- Predlog teksta dokumentacije, uključujući i ovaj dokument.
- Pregled grane i izmjena prije commita.

**Sprint „Završetak projekta“ (osoblje iz korisničkih naloga)**
- Predlog klase `UserAccountDirectory`, prevođenja uloga između naloga i ST-005, testova i izmene demoa `st-005-zamjena`.
- Plan rada pročitan iz timskog dokumenta; odluka da stara metoda `GetByIdAsync` ostane dok se pregled godine ne prebaci.
- Predlog izmjena kojima su iz Application/Staff uklonjeni `.Value!` i nekorištena metoda koja vraća null, po pravilu iz Tim5ConventionsTests.

## Šta sam radila i provjeravala sama
- Unosila sam predložene izmjene, pokretala build i testove i commitovala po koracima.
- Pokrenula sam sve testove projekta (17.12.2026.: 2065 uspješnih, 0 neuspješnih) i demo sa SQLite bazom.
- Sa timom sam provjerila pravilo za zamjenu kada je novi odgovorni već nastavnik na izvođenju.

## Greške i ograničenja AI-ja
- Prvi predlog je odbijao zamjenu ako je novi odgovorni već nastavnik na izvođenju. Poslije dogovora sa timom
  (Stefan Duka) promijenjeno je: takav nastavnik se unapređuje preko `PromoteToResponsible`.
- AI je pogrešno naveo koliko testova ima klasa `SqlitePersistenceTests`, jer Test Explorer prikazuje zbir pokrenutih testova.
- AI nije mogao pokrenuti cijeli projekat kod sebe, pa su mjerodavni build i testovi pokrenuti na mom računaru.
- Prva verzija predloženog koda koristila je `null` provjere, što nije u skladu sa pravilom asistentkinje. Na to je ukazala
  Iva, pa je kod prepravljen po uzoru na njeno rješenje.

## Pravila koja poštujem
- Za kod koji predajem treba da mogu samostalno objasniti šta radi i zašto.
- Na kontrolnim tačkama i odbrani AI ne koristim, osim uz izričito odobrenje asistenta.
- Pravila tima za rad uz AI: [pravila-za-ai.md](pravila-za-ai.md)