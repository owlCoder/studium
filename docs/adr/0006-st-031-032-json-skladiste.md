# ADR-0006: Čuvanje termina i prisustva u JSON fajlovima

- **Status:** Prihvaćen
- **Datum:** 2026-11-30
- **Vlasnici:** tim ST-031/ST-032
- **Pogođene projektne celine:** termini nastave (ST-031); evidencija prisustva (ST-032); izvođenja (ST-005), upis (ST-006) i grupe (ST-019) samo kroz demo podatke

## Kontekst

Termini i prisustvo su do sada postojali samo u memoriji, pa bi se posle svakog restarta aplikacije izgubili. U projektu nema baze podataka. `docs/architecture.md` traži da se izbor skladišta zapiše u ADR-u pre uvođenja.

**Odgovor asistenta (30.11.2026):** baza nije obavezna; JSON je prihvatljiv kao trajno skladište.

## Odluka

1. **Dva fajla, po jedan za svaki port:**
   - `termini.json` za `ISessionRepository` (`JsonSessionRepository`);
   - `prisustvo.json` za `IAttendanceRepository` (`JsonAttendanceRepository`).
2. **Portovi i handleri se ne menjaju.** Menja se samo adapter u `Infrastructure`.
3. **Izbor kroz podešavanja**, sekcija `TeachingSessions`:
   - `JsonDataDirectory`: folder za fajlove; ako nije zadat, skladište je memorijsko;
   - `SeedDemoData`: demo izvođenje, grupe i studenti.
   Oba su uključena samo u `appsettings.Development.json` (`App_Data/st-031-032`, folder je u `.gitignore`). Testovi rade u okruženju `Testing` i i dalje koriste memoriju.
4. **Ceo spisak se upisuje posle svake izmene**, preko privremenog fajla i zamene (`Infrastructure.Persistence.JsonFile`), pa prekid usred upisa ne ostavlja poluzapisan fajl.
5. **Istovremeni zahtevi:** skladišta su Singleton i rade kao memorijska (jedan `lock` za termine; jedna evidencija po terminu, kao u sprintu 3), a fajl se upisuje pod `lock`-om.
6. **Fajl prolazi pravila domena pri učitavanju:**
   - termin nastaje kao Planiran, pa se stanje vraća istim prelazima (`MarkHeld`, `Cancel`);
   - evidencija se vraća kroz `SessionAttendance.Restore`, koja zadržava iste identifikatore zapisa i odbija zapis drugog termina ili dva zapisa za istog studenta.
7. **Neispravan fajl se prijavljuje izuzetkom**, a ne prazni se, da se podaci ne bi tiho izgubili. Fajl se čita pri prvoj upotrebi, a ne pri pokretanju: aplikacija radi dalje, zahtevi za termine i prisustvo dobijaju 503, a kada se fajl popravi, sledeći zahtev ga učita bez ponovnog pokretanja. Ako upis ne uspe, memorija se odbacuje i fajl se ponovo čita, pa nesačuvana izmena ne ostaje vidljiva.
8. **Demo podaci** (`TeachingDemoData`) imaju stalne identifikatore, vezane za demo izvođenje ERS 2026/27 iz `DemoData`, da bi sačuvani termini i posle restarta upućivali na isto izvođenje i iste studente.

## Odbijene alternative

- **Prava baza (npr. SQLite ili PostgreSQL):** nije potrebna po odgovoru asistenta, a traži zajednički dogovor svih timova o tehnologiji i migracijama.
- **Jedan zajednički JSON fajl za ceo projekat:** spajao bi podatke više timova i pravio konflikte; svaki modul čuva samo svoje podatke.
- **Novi objekat iz fajla pri svakom čitanju:** dva istovremena unosa za isti termin bi radila nad dve kopije i drugi upis bi izbrisao prvi. Zato skladište drži jedan objekat po terminu.

## Rizici i ograničenja

- Ceo fajl se prepisuje pri svakoj izmeni; za demo i projekat je dovoljno, za veliki broj termina nije.
- Samo jedan proces sme da koristi isti folder; dve pokrenute instance API-ja bi jedna drugoj prepisivale fajl.
- Izvođenja, grupe i članstvo i dalje su memorijske zamene. Kada timovi ST-005, ST-006 i ST-019 isporuče svoje implementacije, demo podaci se uklanjaju, a identifikatori u fajlovima moraju odgovarati njihovim.
- Dva istovremena zahteva za promenu stanja istog termina (Održan i Otkazan) i dalje mogu oba proći proveru; to rešava provera u domenu i handleru, ne skladište.

## Provera

- `tests/Tests/Infrastructure/TeachingSessions/JsonSessionRepositoryTests.cs`
- `tests/Tests/Infrastructure/Attendance/JsonAttendanceRepositoryTests.cs`
- `tests/Tests/Application/Attendance/SessionAttendanceRestoreTests.cs`
- `tests/Tests/Api/TeachingSessions/JsonStorageApiTests.cs` (termin unet kroz API ostaje posle restarta)
