# STUDIUM: ST-005 Odgovorni nastavnik

Ovaj doprinos pokriva samo deo **„Odgovorni nastavnik"** zahteva ST-005. Dodavanje i uklanjanje saradnika
i pregled spiska rade drugi članovi tima (priča „ST-005: Saradnici na predmetu"), pa nisu deo ovog doprinosa.

## Obim ovog doprinosa
- Administrator dodeljuje odgovornog nastavnika izvođenju.
- Aktivno izvođenje mora imati najmanje jednog odgovornog nastavnika.
- Odgovorni nastavnik ne može ukloniti sebe dok nije određen drugi odgovorni.

## Poslovna pravila (ST-005)
- Aktivno izvođenje mora imati najmanje jednog odgovornog nastavnika.
- Odgovorni nastavnik ne može ukloniti sebe dok nije određen drugi.
- Prekid angažovanja ne briše zapis, nego postavlja `KrajUtc`, pa autorstvo ranijih zapisa ostaje očuvano.

Projektna odluka tima (nije eksplicitno u specifikaciji): ista osoba ne može imati dva aktivna angažovanja na istom izvođenju.

## Pokretanje
Preduslovi: .NET 8 SDK i Git (isto kao u uvodnom delu README-a).

Priloženi **demo katalog predmeta** prikazuje tok `API/ConsoleUi → Application → Domain` i korišćenje interfejsa umesto zavisnosti od konkretne infrastrukture. Endpoint `/demo/courses` i demo podaci **nisu kompletna implementacija ST-003**: nema čuvanja u bazi, uređivanja predmeta, prijavljivanja korisnika niti provere ovlašćenja.

### Delimična ST-003 pretraga (grana tima 9)

`GET /courses?query=ers` pretražuje postojeći demonstracioni katalog po oznaci i nazivu predmeta (bez razlike između velikih i malih slova) i vraća `Id`, `Code` i `Name`. Prazan ili izostavljen `query` vraća sve demonstracione predmete, sortirane po oznaci.

**Ograničenje:** i ovaj endpoint trenutno čita isključivo memorijske demo podatke (`DemoData.CreateCourseReader()`), bez trajne baze, autentifikacije, autorizacije, unosa/izmene/brisanja predmeta i provere jedinstvenosti. Ne tretirati ga kao završen ST-003 niti koristiti za stvarne podatke. Za integraciju potpunog ST-003 potrebni su zasebni zahtevi, validacija i testovi prema projektnoj specifikaciji.

### Početna strana sa karticama predmeta (ST-007, US-7.7)

`GET /` otvara početnu stranu (`src/Api/wwwroot`). Student posle unosa tokena sesije vidi kartice svojih predmeta (naziv i akademska godina) iz zaštićenog `GET /pocetna`. U Development okruženju API pri pokretanju ispisuje demo token studenta. Detalji, dijagram toka i testovi: [docs/2/us-7.7-kartice-izvodjenja.md](docs/2/us-7.7-kartice-izvodjenja.md), odluka: [ADR-0004](docs/adr/0004-web-prikaz-pocetne-strane.md).

### Registar podržanih funkcija (ST-007, US-7.6)

Sistem vodi listu podržanih vrsta aktivnosti (obaveštenje, materijal, zadatak) i funkcionalnih oblasti, kako početni pregled ne bi prikazivao veze ka funkcijama koje ne rade. Lista je u `src/Infrastructure/Dashboard/SupportedFeatures.cs`, a pravila u `src/Domain/Dashboard/FeatureRegistry.cs`. Nepodržana vrsta aktivnosti se ne broji u otvorenim aktivnostima (US-7.3) i nema vezu na početnoj strani (US-7.4, US-7.10). `GET /features` vraća podržane vrste i oblasti, a `GET /features/activity-types/{vrsta}` proverava da li je vrsta podržana; isti spisak ispisuje i konzolna aplikacija (`dotnet run --project src/ConsoleUi -- st-007`). Testovi: `tests/Tests/Domain/Dashboard`, `tests/Tests/Application/Dashboard`, `tests/Tests/Infrastructure/Dashboard`.

### Servis početnog pregleda (ST-007, US-7.4)

Jedan servis, `GetHomeOverviewHandler`, sastavlja ceo početni pregled iz izvornih evidencija: izvođenja iz US-7.1 i US-7.2, broj otvorenih aktivnosti iz US-7.3 i veze prema registru podržanih funkcija (US-7.6). Servis nema keš ni sopstvene kopije članstva, rokova i stanja, pa svaki zahtev ponovo čita izvore. Zaštićeni `GET /pocetna` vraća JSON sa listama `teaching` („Predajem”) i `enrolled` („Upisan sam”); bez važeće sesije vraća 401. Kod: `src/Application/Home`, endpoint u `src/Api/Home/HomeEndpoints.cs`. Testovi: `tests/Tests/Application/Home/GetHomeOverviewHandlerTests.cs` (spajanje US-7.1–7.3, isto izvođenje samo jednom, drugi poziv ponovo čita izvor, prazan pregled, prazan ID).

### Veze ka sadržaju i obavezama (ST-007, US-7.10)

Kartica na početnoj strani ima vezu ka stranici izvođenja, ka podržanim delovima predmeta i ka svakom otvorenom zadatku (`openTasks` u `GET /pocetna`). Šta je otvoreno odlučuje isto pravilo kao bedž (US-7.3, US-7.9), a vezu pravi registar (US-7.6), pa nacrt i nepodržane funkcije nemaju vezu. Ovlašćenje se proverava i pri otvaranju veze, ne samo pri prikazu: `GET /offerings/{id}`, `/offerings/{id}/{deo}` i `/offerings/{id}/assignments/{zadatakId}` vraćaju 404 za tuđ predmet i za nacrt koji otvara student, a 401 bez sesije. Kod: `src/Application/Home` (`OpenTaskLinkReader`, `CheckContentAccessHandler`), `src/Api/Home/HomeEndpoints.cs` i `src/Api/wwwroot/js/offering-links.js`. Testovi: `tests/Tests/Application/Home` (`OpenTaskLinkReaderTests`, `HomeOverviewOpenTaskLinksTests`, `CheckContentAccessHandlerTests`), `tests/Tests/Api/ContentLinkEndpointTests.cs` i `tests/Web/offering-links.test.mjs`. Ručna provera: u Development okruženju ERS ima jedan objavljen zadatak i jedan nacrt; demo student vidi vezu samo ka objavljenom, a klik na vezu ispisuje šta je otvoreno.

### Testovi prihvatanja početnog pregleda (ST-007, US-7.12)

Automatski testovi prihvatanja (`tests/Tests/Acceptance`) proveravaju ceo početni pregled nad pravim komponentama US-7.1–7.10 i kroz zaštićeni `GET /pocetna`: student iz dva predmeta sa jednim otvorenim zadatkom vidi oba predmeta i vezu ka zadatku, promena roka se vidi već pri sledećem zahtevu, odgovor se ne kešira i meri se vreme odgovora za korisnika sa 10 izvođenja. Podaci u testovima su sintetički. Pokretanje samo testova prihvatanja:

    dotnet test Solution.sln --filter "TestCategory=Acceptance" --logger "console;verbosity=detailed"

Rezultati izvršavanja i merenja: [docs/2/us-7.12-testovi-prihvatanja.md](docs/2/us-7.12-testovi-prihvatanja.md).

## Preduslovi

- .NET **8 SDK** (`dotnet --version`)
- Git
- Visual Studio / Visual Studio Code / Rider ili terminal

## Prvo pokretanje

```bash
dotnet restore Solution.sln
dotnet build Solution.sln --configuration Release
dotnet test Solution.sln --configuration Release --filter "FullyQualifiedName~AngazovanjeNastavnikaTests"
```

Demo scenario (konzola):

```bash
dotnet run --project src/ConsoleUi
```
Baza nije podešena: šablon za sada koristi memorijski adapter.

## Dijagrami
- [Dijagram arhitekture](<docs/dijagram arhitekture ST-005 Odgovorni nastavnik.jpeg>)
- [Dijagram toka podataka (DFD)](<docs/dijagram toka podataka(DFD) ST 005 Odgovorni nastavnik.jpeg>)

## KT1 scenario (ST-031 i ST-032)

```bash
dotnet run --project src/ConsoleUi -- st-031-032
```

Komanda pokreće scenario kontrolne tačke: odbijen termin koji se završava pre početka, kreiranje termina, označavanje kao Održan, spisak podobnih studenata, unos prisustva i prikaz da student bez unosa ostaje `Neevidentirano` (ne `Odsutan`), kao i odbijanje unosa na otkazan termin.

### Provera oba scenarija

1. `dotnet run --project src/ConsoleUi` → prva linija je `STUDIUM | Demonstracija čitanja kataloga (nije ST-003)` i ispisuje listu predmeta.
2. `dotnet run --project src/ConsoleUi -- st-031-032` → prva linija je `STUDIUM | KT1 scenario (ST-031 + ST-032)`, a u koraku 6 Marko ima stanje `Neevidentirano`.

## Kako nastaviti

## Zavisnosti od drugih delova
- ST-001: korisnički nalozi (aktivan nalog odgovarajuće uloge)
- ST-002: prijava i provera ovlašćenja (ko je prijavljen i koje je uloge)
- ST-004: izvođenja predmeta (stanje izvođenja; priča „ST-004: Domen i baza" sadrži entitet `TeachingAssignment`)
- ST-089: evidencija promena (planirano)

## Stanje implementacije (KT1)
Urađeno (samo domenski sloj, `src/Domain/Courses/ST005Magdalena.cs`):
- Entitet `AngazovanjeNastavnika` sa validacijom pri kreiranju, bez javnih settera, i prekid angažovanja umesto brisanja.
- Enum `UlogaNaPredmetu` (OdgovorniNastavnik, Nastavnik, Asistent).
- Pravila u `OdgovorniNastavnikPravila`: provera dodele i provera prekida (bar jedan odgovorni na aktivnom izvođenju).
- NUnit testovi domena: `AngazovanjeNastavnikaTests`.
- Dijagram arhitekture i DFD.

Nije urađeno (planirano do KT2):
- Slučaj upotrebe „dodela odgovornog nastavnika" u `Application` sa portovima ka ST-001/ST-004.
- Perzistencija: migracija i unique indeks. Treba uskladiti sa članom koji radi `TeachingAssignment` (ST-004: Domen i baza), da se entitet ne duplira.
- API/konzolni ulaz.
- Provera ovlašćenja (ST-002): samo administrator dodeljuje odgovornog.
- Dodavanje i uklanjanje saradnika i spisak: odgovornost priče „ST-005: Saradnici na predmetu".

## Demo (KT1)
Pokrenuti testove iz odeljka „Pokretanje". Testovi pokazuju:
1. Pokušaj prekida jedinog odgovornog nastavnika na aktivnom izvođenju se odbija.
2. Prekid je dozvoljen kada postoji drugi aktivni odgovorni.
3. Isti korisnik ne može dvaput biti aktivan na istom izvođenju.

Materijali predmeta i detaljna projektna specifikacija predstavljaju izvor poslovnih zahteva; primeri u repozitorijumu služe isključivo za početnu organizaciju koda.

## Pokretanje

1. Kloniraj repozitorijum i otvori solution u Visual Studiju.
2. Instaliraj .NET 8 SDK (`dotnet --list-sdks` treba da prikaže liniju koja počinje sa `8.0.`).
3. Desni klik na projekat `ConsoleUi`, pa **Set as Startup Project**.
4. Pokreni sa **Ctrl+F5**.

Očekivani ispis polaznog demoa: naslov "STUDIUM | Demonstracija čitanja kataloga"
i spisak predmeta (ERS, OIB). Program se završava sa kodom 0.

Testovi: **Test → Run All Tests** (NUnit, projekat `Tests`).

## Struktura rješenja

| Projekat | Uloga |
|---|---|
| `Domain` | Entiteti i pravila koja važe uvijek (validacija u konstruktoru) |
| `Application` | Servisi i interfejsi, provjera ovlašćenja |
| `Infrastructure` | Repozitorijumi i čuvanje podataka |
| `ConsoleUi` | Izvršni projekat, konzolni meniji |
| `Api` | Rezervisano za API sloj |
| `Tests` | NUnit testovi |

Svaka funkcionalna cjelina ima svoj folder u Domain, Application i Infrastructure
(npr. `Courses`). Novi kod ide u isti obrazac.

## Rad u Git-u

- Grane: `feature/st-XXX-opis-tim-5`, svaka osoba radi u svojoj grani.
- Ne commit-ovati direktno u `main`; za svaku izmjenu otvara se Pull Request.
- Prije rada: `git pull`.
- Ne commit-ovati lozinke ni `.env` fajlove.

## Tim 5: ST-004 i ST-005

Akademske godine i izvođenja predmeta (ST-004), te nastavnici i saradnici na
predmetu (ST-005).Plan, pravila i zavisnosti: [plan](docs/tim5/plan.md).
Dijagrami: [arhitektura](docs/tim5/dijagram-arhitekture.drawio.png), [tok podataka](docs/tim5/dijagram-toka-podataka.drawio.png).
