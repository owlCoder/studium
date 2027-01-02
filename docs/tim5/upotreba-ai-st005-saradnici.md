# Upotreba alata veštačke inteligencije: ST-005 saradnici (Iva Vukanović, tim 5)

## Alat
Claude (Anthropic), korišćen kao asistent u razgovoru tokom rada na delu ST-005 „saradnici na predmetu"
(KT1, KT2 i sprint „Dovršavanje funkcionalnosti", 8.12. – 21.12.2026.). Claude nema pristup mom računaru.
Sve izmene sam unosila, gradila, testirala i commitovala sama u Visual Studiju.

## Za šta je AI korišćen
- Objašnjenje zahteva i plan rada po koracima.
- Predlog koda: `AddCollaboratorHandler`, `RemoveCollaboratorHandler`, `ITeachingStaffQueries`
  (uključujući novu `IsAdministratorAsync`), demo `St005Demo` i demo `St005RemovalScenario` (SQLite).
- Predlog testova za saradnike (`CollaboratorTests`): pozitivni i negativni slučajevi, konkurentno dodavanje, autorstvo pri uklanjanju.
- Uklanjanje `null` vrednosti iz mog koda (PR #252) i usklađivanje uklanjanja sa Magdaleninim pravilima i porukama
  (`ResponsibleTeacherRules.CheckRemoval`, `ResponsibleTeacherMessages.Explain`).
- Predlog teksta dokumentacije (README, `st-005-saradnici-uklanjanje.md`, ovaj dokument) i dijagram toka uklanjanja (slika).
- Pomoć oko Visual Studija i Gita (grane, commitovi, Pull Request), jer radim samo kroz grafički interfejs.

## Šta sam radila i proveravala sama
- Unosila sam predložene izmene, radila Rebuild i pokretala testove nakon svakog koraka.
- Test Explorer, filter `Class:CollaboratorTests`: 26 uspešnih, 0 neuspešnih.
- Pokrenula sam demo `st-005-uklanjanje` i proverila da uklonjeni zapisi ostaju sačuvani posle ponovnog otvaranja baze.
- Pretražila sam svoje fajlove za `null` (Ctrl+Shift+F).
- Nisam menjala tuđe fajlove (Magdalenina pravila i poruke, deljene interfejse); dogovor oko njih vodila sam sa Magdalenom.

## Greške i ograničenja AI-ja
- AI je u jednom trenutku predložio izmenu deljenih interfejsa i pomoćni fajl; to sam odbila jer nisu moji, pa je rešenje
  napravljeno u mom delu koda.
- Predlozi su sadržali sitne greške (npr. pogrešno napisano ime metode), koje je uhvatio Rebuild.
- AI nije mogao da pokrene projekat, pa su merodavni build, testovi i demo pokrenuti na mom računaru.
- AI je jednom pogrešno protumačio broj testova u Test Exploreru (zbir svih pokrenutih, a ne samo moje klase).

## Pravila koja poštujem
- Za kod koji predajem treba da mogu samostalno da objasnim šta radi i zašto.
- Na kontrolnim tačkama i odbrani AI ne koristim, osim uz izričito odobrenje asistenta.

## Sprint 4: pravila za rad uz AI

Za rad uz AI u timu 5 postoji zajednički dokument sa pravilima: [pravila-za-ai.md](pravila-za-ai.md). Ovaj dokument sam pisala po njemu.

U ovom sprintu AI mi je pomogao da napišem `pravila-za-ai.md`: predložio je nacrt, a ja sam pravila uporedila sa stvarnim testom `Tim5ConventionsTests` (šta on zaista proverava) i napisala pošteno koje se pravilo proverava automatski, a koje pregledom koda. Primer upotrebe na pravoj izmeni (`RemoveCollaboratorHandler`) opisan je u delu 4 tog dokumenta, zajedno sa onim što sam ja ispravila (strožiji test).