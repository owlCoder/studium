# Upotreba AI alata (tim 2)

Kratka evidencija odluka donetih uz AI alat: šta je traženo, šta je prihvaćeno ili odbijeno i čime je provereno.

## Oblik zapisa

- **Zadatak:** šta je traženo.
- **Alat:** alat i način rada.
- **Kontekst:** datoteke i testovi.
- **Predlog AI alata:** sažetak predloga.
- **Odluka tima:** prihvaćeno ili odbijeno, sa razlogom.
- **Provera:** izvršena komanda ili test.

## Mateja Klincov (US-7.1, US-7.7, US-8.1, US-8.7)

Alat: Claude (Anthropic), razgovor.

### 1. Mermaid dijagram toka (US-7.7) — prihvaćeno

- **Zadatak:** prikazati tok od početne strane do kartica, i kada sesija ne važi.
- **Kontekst:** `pocetna.js`, `home-api.js`, `GET /pocetna`.
- **Predlog AI alata:** `sequenceDiagram` sa granom za odgovor 401 umesto izuzetka.
- **Odluka tima:** prihvaćeno; u `docs/2/us-7.7-kartice-izvodjenja.md`.
- **Provera:** poređenje dijagrama sa kodom.

### 2. Model obaveštenja i JSON tabela (US-8.1) — prihvaćeno

- **Zadatak:** model, port tabele i migracija, uz trajno čuvanje.
- **Kontekst:** `AGENTS.md`, `Domain.Common.Result`, ADR-0006, ADR-0007.
- **Predlog AI alata:** `Validate()` vraća `Result`, nepostojeće obaveštenje je prazan objekat, tabela u JSON fajlu sa verzijom.
- **Odluka tima:** prihvaćeno; zapisano u ADR-0008.
- **Provera:** Run All u Visual Studiju; nastaje `obavestenja.json`.

### 3. Memorijsko skladište i `try/catch` (US-8.1) — odbijeno

- **Zadatak:** gde čuvati obaveštenja i kako obraditi oštećen fajl.
- **Kontekst:** `AnnouncementJsonFile.cs`, pravila tima.
- **Predlog AI alata:** dodatna memorijska implementacija i `try/catch` pri čitanju.
- **Odluka tima:** odbijeno; zahtev je trajno čuvanje, a pravila ne dozvoljavaju `try/catch`.
- **Provera:** test `UpisanoObavestenje_OstajePosleRestarta`.

### 4. Uklanjanje `null`, `!` i izuzetaka (ST-007) — prihvaćeno

- **Zadatak:** zameniti `null`, `??`, `?.`, `!`, `try/catch` i `throw` u mom kodu.
- **Kontekst:** grana `feature/st-007-pocetni-pregled-korisnika`.
- **Predlog AI alata:** `is` provere i prazni objekti u C#, `.then(uspeh, neuspeh)` u JavaScript-u, `fake-dom` bez `null`.
- **Odluka tima:** prihvaćeno; zajednički `Result<T>` (ST-004) nije menjan.
- **Provera:** Run All i `node --test tests/Web/` (90/90); commit `34b2336`.

### 5. Izgled forme i JavaScript (US-8.7) — prihvaćeno

- **Zadatak:** izgled forme za pisanje obaveštenja i objašnjenje kako JavaScript moduli rade zajedno.
- **Kontekst:** `obavestenje.html`, `pocetna.css`, `announcement-form.js`.
- **Predlog AI alata:** raspored forme kroz `flex` u postojećem `pocetna.css`, pravilo `.confirm-panel[hidden]` da se potvrda ne vidi pre klika, i objašnjenje modula, `import`/`export` i fabričke funkcije.
- **Odluka tima:** prihvaćeno; stil je dodat u postojeći CSS, bez novog fajla.
- **Provera:** ručno u pregledaču (polja, greške ispod polja, potvrda povlačenja) i `node --test "tests/Web/*.test.mjs"`.