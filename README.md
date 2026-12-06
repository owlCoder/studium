# STUDIUM

**STUDIUM** je studentski projekat iz predmeta **Elementi razvoja softvera (ERS)**, Fakultet tehničkih nauka, Univerzitet u Novom Sadu. Cilj je razvoj informacionog sistema za podršku nastavi i studentskom radu.

Polazni dokument projekta je specifikacija sa funkcionalnim zahtevima **ST-001–ST-100**. Ona definiše očekivano ponašanje, poslovna pravila i primere. Kod iz ovog repozitorijuma **nije kompletna implementacija** specifikacije.

## Šta je pripremljeno

Početni šablon, napravljen po uzoru na nastavni primer Logger–Blogger, sadrži:

| Projekat | Odgovornost |
| --- | --- |
| `Domain` | Domenski entiteti i invarijante; ne zavisi od drugih projektnih slojeva |
| `Application` | Slučajevi upotrebe, portovi (interfejsi) i izlazni modeli |
| `Infrastructure` | Tehničke implementacije portova; na početku memorijski adapter |
| `Api` | Minimalni HTTP ulaz i composition root |
| `ConsoleUi` | Jednostavan konzolni ulaz za demonstraciju istog slučaja upotrebe |
| `Tests` | NUnit/Moq testovi domena, aplikacionog sloja i adaptera |

Priloženi **demo katalog predmeta** prikazuje tok `API/ConsoleUi → Application → Domain` i korišćenje interfejsa umesto zavisnosti od konkretne infrastrukture. Endpoint `/demo/courses` i demo podaci **nisu implementacija ST-003**: nema čuvanja u bazi, uređivanja predmeta, prijavljivanja korisnika niti provere ovlašćenja.

## Preduslovi

- .NET **8 SDK** (`dotnet --version`)
- Git
- Visual Studio / Visual Studio Code / Rider ili terminal

## Prvo pokretanje

```bash
git clone https://github.com/owlCoder/studium.git
cd studium
dotnet restore Solution.sln
dotnet build Solution.sln --configuration Release
dotnet test Solution.sln --configuration Release
dotnet run --project src/ConsoleUi
dotnet run --project src/Api
```

Poslednje dve komande pokreću alternativne ulaze; nisu potrebne istovremeno. API ispisuje adresu u terminalu. Proveriti `GET /health` i demonstracioni `GET /demo/courses`.

## Kako nastaviti

1. Pročitati [specifikaciju i mapiranje zahteva](docs/requirements/README.md) i odabrati dodeljeni zahtev ST-xxx.
2. Opisati poslovna pravila i kriterijume prihvatanja pre pisanja implementacije.
3. Odrediti granice: model u `Domain`, orkestracija u `Application`, implementacija zavisnosti u `Infrastructure`, ulaz u `Api` ili `ConsoleUi`.
4. Dodati testove za uspešne, granične i odbijene ishode; proveriti prava pristupa na nivou zapisa.
5. Raditi na grani `feature/<st-oznaka>-<opis>` i otvoriti Pull Request.
6. Za bitne projektantske odluke koristiti [ADR šablon](docs/templates/adr.md).

**Bezbednost:** početni šablon ne sadrži autentifikaciju, trajnu bazu niti produkcionu konfiguraciju. Ne izlagati ga internetu kao gotovu aplikaciju. Ne koristiti demonstracione vrednosti kao produkcione kredencijale.

## Dokumentacija

- [Uputstvo za doprinos](CONTRIBUTING.md)
- [Arhitektonske granice](docs/architecture.md)
- [ST-001–ST-100: indeks svih zahteva](docs/requirements/ST-INDEX.md)
- [Praćenje zahteva i kriterijumi prihvatanja](docs/requirements/README.md)
- [Vodič za prvi doprinos](docs/first-contribution.md)
- [Smernice za model podataka](docs/data-model-guidelines.md)
- [Predlog razvojnog toka prema oblastima ERS](docs/learning-path.md)
- [Pravila za AI agente](AGENTS.md)
- [ADR šablon](docs/templates/adr.md)
- [ADR-0007: Čuvanje korisnika i lozinki](docs/adr/0007-cuvanje-korisnika-i-lozinki.md)

Materijali predmeta i detaljna projektna specifikacija predstavljaju izvor poslovnih zahteva; primeri u repozitorijumu služe isključivo za početnu organizaciju koda.

## Korisnici, lozinke i čuvanje (ST-002, tim 9)

Aktivacija, prijava, promena lozinke i provera ovlašćenja koriste jedno skladište korisnika.

- Pri `dotnet run --project src/Api` korisnici se čuvaju u `src/Api/App_Data/st-002/korisnici.json` (podešavanje `Users:JsonDataDirectory` u `launchSettings.json`); promene ostaju posle restarta. Testovi rade u memoriji.
- Korisničko ime je jedinstveno bez razlike u veličini slova (`lower(username)`).
- Lozinke se čuvaju samo kao PBKDF2-SHA256 heš sa solju; vreme se čita samo preko `IClock`.
- Neispravan fajl se prijavljuje greškom i ne briše se; demo korisnici se upisuju samo kada fajl još ne postoji.
- Demo nalozi: `Ana.Petrovic` (student), `admin` (administrator), `stari.nalog` (deaktiviran), lozinka `Demo-Lozinka-1`.

Kod: `src/Application/Users/IUserRepository.cs`, `src/Infrastructure/Users/JsonUserRepository.cs`, `src/Infrastructure/Security/Pbkdf2PasswordHasher.cs`, `src/Application/Time/IClock.cs`. Testovi: `tests/Tests/Infrastructure/JsonUserRepositoryTests.cs`, `tests/Tests/Infrastructure/Pbkdf2PasswordHasherTests.cs`. Odluka: [ADR-0007](docs/adr/0007-cuvanje-korisnika-i-lozinki.md).

## Aktivacija naloga (ST-002, tim 9)

Nalog se kreira bez lozinke i dobija jednokratni aktivacioni token sa rokom važenja. Korisnik tokenom postavlja prvu lozinku, posle čega može da se prijavi.

- Endpoint: `POST /api/auth/activate` sa telom `{ "username", "token", "newPassword" }`; uspeh vraća 204, svako odbijanje 400.
- Token se čuva samo kao SHA-256 heš, poredi se u konstantnom vremenu i važi do roka (`IClock`).
- Posle postavljanja lozinke token se poništava; ponovna upotreba se odbija. Novi token poništava prethodni.
- Nepoznat nalog, pogrešan, istekao ili iskorišćen token i deaktiviran nalog daju isti odgovor. Aktivacija ne menja `IsActive`.
- Lozinka mora imati najmanje 8 znakova.

Kod: `src/Domain/Users/User.cs`, `src/Application/Auth/ActivateAccountHandler.cs`, `src/Infrastructure/Users/JsonUserRepository.cs`, `src/Api/Users/AccountEndpoints.cs`. Testovi: `tests/Tests/Application/ActivateAccountTests.cs` (uključuje primer iz specifikacije).

Demo: nalog `novi.nalog`, token `demo-aktivacioni-token` (važi 24h od prvog pokretanja). Za ponovno isprobavanje obrisati `src/Api/App_Data/st-002/korisnici.json`.

Nije obuhvaćeno: izdavanje tokena pri kreiranju naloga (ST-001).
