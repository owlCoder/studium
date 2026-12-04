# ST-011 / US-02 — Čuvanje, otvaranje i izmena nacrta

## Izvor i obim

Tapiz trenutno nije dostupan. Kriterijumi potiču iz ranije sačuvanog timskog backloga koji je dostavljen u zadatku; aktuelna Tapiz kartica nije proverena. Pre integracije tim treba da potvrdi usklađenost sa specifikacijom ST-011 i karticom kada postane dostupna.

Rad je započet sa čistim radnim stablom na grani `feature/st-011-Kreiranje-individualnog-zadatka`. Posle `git fetch origin`, lokalni `main` je osvežen fast-forward postupkom na `01773b2`. Implementacija je na novoj grani `feature/st-011-us-02-nacrt-zadatka`. Posle pregleda, na zahtev korisnika, izmene se čuvaju lokalnim commitom, bez pusha, PR-a ili merge-a.

## Šta je već postojalo

- `Assignment.CreateDraft`, status `Draft`, veza sa izvođenjem i validacija naziva.
- `CreateAssignmentHandler`, `IAssignmentDraftWriter` i memorijsko skladište.
- `POST /api/offerings/{offeringId}/assignments` i konzolni scenario kreiranja.
- `AssignmentCreationAccess`: nastavnik mora biti angažovan na konkretnom izvođenju.
- Objavljivanje preko `PublishAssignmentHandler` i domenskog `Publish`; naknadni pregled US-02 ispravlja njihovo usklađivanje sa konkurentnom izmenom u memorijskom skladištu.
- Studentski pregled i direktan pristup preko ST-007, uz nezavisno skladište `InMemoryActivityStore`.
- `SubmitWorkHandler` odbija nacrt preko svog porta `IAssignmentReader`; API ulaz i produkcijski adapter tog porta još nisu povezani.

## Šta je dodato i kako radi

Ovlašćeni nastavnik može da pročita i zameni podatke postojećeg nacrta. Server pronalazi zapis, proverava njegovo stvarno izvođenje i koristi istu proveru prava kao pri kreiranju. Student, nastavnik drugog izvođenja, nepostojeći zapis i objavljeni zadatak na ulazu za nacrt dobijaju isti odgovor 404, bez sadržaja nacrta.

Izmena pravi novi domenski objekat preko postojeće fabrike `Assignment.CreateDraft`. ID i izvođenje uzimaju se iz sačuvanog zapisa, nikada iz tela zahteva. Prethodni objekat ostaje netaknut dok čuvanje ne uspe. Skladište radi uslovnu zamenu (`TryUpdate`): ako je drugi zahtev već zamenio pročitani objekat, izmena se odbija sa 409. Ovo štiti preklopljene serverske izmene; nije verzionisanje formulara od trenutka kada ga korisnik otvori.

Pravila nacrta ostaju postojeća: naziv je obavezan; opis, uputstvo i rok mogu biti `null`. Prošli rok se ne zabranjuje. PUT šalje celokupne promenljive podatke; izostavljena opciona polja postaju `null`.

| Fajl | Jednostavno objašnjenje |
|---|---|
| `src/Application/Assignments/AssignmentDraftDetails.cs` | Komanda kaže šta nastavnik menja; DTO je bezbedna kopija podataka koji se vraćaju čitaocu. |
| `src/Application/Assignments/AssignmentDraftHandler.cs` | Koordinira čitanje, serversku proveru prava, validaciju i čuvanje; vraća postojeći tip `Domain.Results.Result`. |
| `src/Application/Assignments/IAssignmentDraftEditor.cs` | Novi port za uslovnu zamenu nacrta, uz pravilo da neuspeh ne menja zapis. Postojeći portovi ostaju isti. |
| `src/Application/Assignments/IAssignmentPublicationWriter.cs` | Dodatna mogućnost skladišta da proveri aktuelni zapis i objavi ga atomski u odnosu na izmenu nacrta. |
| `src/Application/Assignments/PublishAssignmentHandler.cs` | Posle postojeće provere prava koristi atomsku objavu ako je skladište podržava. Postojeći konstruktor, rezultat i rezervni tok za druge repozitorijume ostaju sačuvani. |
| `src/Infrastructure/Assignments/InMemoryAssignmentDraftWriter.cs` | Postojeće skladište implementira novi port, čuva identitet, izvođenje i status i odbija zastarelu zamenu. |
| `src/Api/Controllers/AssignmentsController.cs` | Dodaje GET i PUT za nacrt i prevodi rezultate u HTTP odgovore; odgovori imaju `Cache-Control: no-store`. Postojeći POST ostaje isti. |
| `src/Api/Program.cs` | Povezuje handler i novi port sa istim singleton skladištem koje koristi kreiranje. |
| `tests/Tests/Application/Assignments/AssignmentDraftHandlerTests.cs` | Proverava ceo tok kroz stvarno memorijsko skladište, pristup, validaciju, neuspešno čuvanje, otkazivanje i konflikt. |
| `tests/Tests/Application/Assignments/AssignmentDraftPublicationConcurrencyTests.cs` | Kontrolisano prepliće objavu i izmenu nad istim skladištem i proverava oba redosleda, ponovnu validaciju i 50 paralelnih pokušaja. |
| `docs/tim14/st-011-us-02-nacrt-zadatka.md` | Ovaj opis, granice integracije, demonstracija i predlog PR-a. |

Slojevi: API → Application handler → postojeći portovi pristupa/čitanja i novi port izmene → Infrastructure memorijsko skladište. Domain se koristi bez izmena.

## API

| Metod i putanja | Ishod |
|---|---|
| `POST /api/offerings/{offeringId}/assignments` | Postojeće kreiranje, 201 i `assignmentId`. |
| `GET /api/offerings/{offeringId}/assignments/{assignmentId}/draft` | 200 i podaci nacrta sa statusom `"Draft"`. |
| `PUT /api/offerings/{offeringId}/assignments/{assignmentId}/draft` | 200 i sačuvani podaci; ID i izvođenje su isti. |

GET/PUT bez prijave vraćaju 401. Nedostupan nacrt vraća 404, neispravan naziv/telo 400, preklopljena izmena 409, otkazan zahtev 499. Neočekivana greška se ne prikazuje kao uspešno čuvanje.

## Identitet, zamenske komponente i integracija

Novi ulazi koriste postojeći `[Authorize]` i postojeći `IAssignmentCreationAccess` iz API registracije:

- Za prijavu sesijom identitet dolazi iz postojećeg `SessionAuthenticationHandler`; aktivno angažovanje i nastavničko zaduženje za izvođenje čitaju se kroz `IStaffOfferingsReader`.
- Dok autentifikacija i izvor angažovanja ne budu integrisani sa konačnim evidencijama, API koristi već postojeće `InMemorySessionReader`, `InMemoryAccountStatusReader` i sintetički `DemoData.CreateStaffOfferingsReader`.
- Za lokalni Development/KT1 demo ostaje postojeći `DemoAuthHandler` sa sintetičkim `X-Demo-UserId` i `DemoData.CreateOfferingAccessReader`. To nije produkcijska autentifikacija. Novi kod ne uvodi drugi izvor identiteta ili angažovanja.
- Demo režimi imaju različite ID-jeve izvođenja. Primer ispod koristi samo postojeći KT1 demo i njegove ID-jeve; njih ne treba mešati sa ID-jevima iz sesijskog ST-007 primera.

Preostale integracije sa drugim timovima, bez menjanja njihovih ugovora:

1. **ST-007 pregled i direktna veza:** `OpenTaskLinkReader` i `CheckContentAccessHandler` već skrivaju neobjavljene aktivnosti. Njihov `InMemoryActivityStore` još nije adapter nad ST-011 skladištem. Potreban je dogovor o adapteru nad jednim izvornim stanjem, sa istim ID-jem, izvođenjem i statusom, bez paralelnog kopiranja zadataka. U ovom radu nije dodat opšti endpoint za listu ST-011 zadataka.
2. **ST-012 predaja:** `SubmitWorkHandler` odbija `AssignmentState.Draft` sa `AssignmentNotOpen` i ne poziva čuvanje. Nema povezanog HTTP ulaza za predaju niti implementacije `IAssignmentReader` nad ST-011 skladištem. Adapter treba da prenese status i izvođenje; postojeći `AssignmentInfo` zahteva nenull rok, dok nacrt dozvoljava `null`. Predlog za usaglašavanje je prenos nullable roka uz proveru objavljenog statusa pre provere roka, bez izmišljene vrednosti roka. Ugovor u ovom zadatku nije promenjen.
3. **Objavljivanje:** tokom pregleda je reprodukovana i ispravljena greška gubitka uspešne izmene. `PublishAssignmentHandler` sada koristi dodatni port `IAssignmentPublicationWriter` kada ga skladište podržava. Memorijska objava i zamena nacrta dele isti `lock`; objava ponovo čita i validira aktuelne podatke unutar te zaštite i ne radi naknadni bezuslovni upis starog objekta. Ako izmena pobedi, objavljuju se novi podaci (ili se objava odbija ako su nepotpuni). Ako objava pobedi, zakašnjela izmena se odbija. Ovim tokovima objavljen zadatak ne može postati Draft. API/konzolni ulaz objave još nije povezan, pa je dokaz integracioni test handlera nad istim skladištem. Za druge implementacije repozitorijuma bez novog porta sačuvan je stari tok; njihova garancija konkurentnosti zahteva dogovor o implementaciji atomske objave. Direktno mutiranje objekta dobijenog kroz `FindById` ili proizvoljno pozivanje starog `SaveAsync` zaobilazi ovu zaštitu; to nisu ulazi korisnika aplikacije i ne treba ih koristiti za novu integraciju.

Ovo nisu dokazi završene integracije predaje i studentskog pregleda sa stvarno kreiranim ST-011 nacrtom. Dokazani su novi API tok i postojeća pravila njihovih zasebnih ulaznih tačaka.

Memorija se briše gašenjem API-ja. Nisu uvedeni baza, migracije, US-11 ili nova poslovna pravila. Otvoreno ostaje timsko potvrđivanje postojećeg obaveznog naziva i dozvoljenih polja nacrta prema aktuelnoj specifikaciji/backlogu.

## Izvršene provere

Datum: 4. decembar 2026.

- `dotnet build Solution.sln --configuration Release`: posle pregleda uspešan, 0 grešaka i 2 postojeća upozorenja: dupli `using Application.Users` u API-ju i nullable pristup u `CreateUserHandlerTests`. Nema novih upozorenja iz US-02.
- Prva implementacija: `dotnet test Solution.sln --configuration Release`: 1143 uspešna, 3 preskočena, 0 neuspešnih, ukupno 1146. Naknadna provera konkurentnosti i konačni rezultat opisani su ispod.
- Stvarni lokalni HTTP pozivi u KT1 režimu: POST 201; GET/PUT 200; isto izvođenje i ID; status `Draft`; ponovno čitanje odgovara sačuvanoj izmeni; `no-store`; neispravan naziv 400 bez promene; student GET/PUT 404; bez prijave 401; pogrešno izvođenje 404.
- Novi testovi: uspešna izmena svih polja, brisanje opcionih polja, prošli rok, nevažeći naziv, nepostojeći/prazni ID-jevi, pogrešno izvođenje, student/asistent/administrator/nastavnik drugog izvođenja/bez identiteta, objavljeni zadatak, otkazivanje, neuspešno čuvanje i uslovna zamena.
- Ponovo izvršeni postojeći testovi: `OpenTaskLinkReaderTests.VezaKaNacrtuZadatka_SeNePojavljujeStudentu`, `CheckContentAccessHandlerTests.StudentNeOtvaraNacrtZadatka_NiPrekoRucnoUpisaneVeze` i `SubmitWorkHandlerTests.HandleAsync_AssignmentNotPublished_IsRejectedAndNotSaved` za `Draft`.

Sandbox build nije davao izlaz, pa je za proveru pokrenut i uspešno završen build van sandbox-a; prvi proces je zatim otkazan. HTTP provera takođe je zahtevala dozvolu za lokalnu konekciju. Nisu čitani lokalni `.env` fajlovi ili tajne.

## Pregled pre commita: kriterijumi i granice dokaza

„HTTP” znači stvarni API proces sa njegovim memorijskim skladištem. „Integracioni test” spaja stvarne handlere i memorijsko skladište, ali ne predstavlja korisnički HTTP ulaz. „Izolovani test” proverava pravilo sa zamenskim zavisnostima ili zasebnim skladištem.

| Kriterijum | Ostvareno i provereno |
|---|---|
| Ovlašćeni nastavnik čuva nacrt | Da: postojeći POST, stvarni HTTP tok. |
| Sačuvani status je Draft | Da: GET iz istog skladišta posle POST-a. |
| Nastavnik ponovo otvara i menja nacrt | Da: GET → PUT → GET kroz stvarni API. |
| Izmena zadržava ID i izvođenje | Da: isti ID i `courseOfferingId` u stvarnim HTTP odgovorima. |
| Posle uspešne izmene ostaje Draft | Da: stvarni PUT/GET. Naknadna uspešna objava ga očekivano menja u Published. |
| Nastavnik drugog izvođenja nema pristup ni izmenu | Implementirano u stvarnom handleru; provereno integracionim testom sa stvarnom proverom prava i skladištem. Nije demonstrirano sa dva nastavnika preko HTTP-a; postojeći KT1 demo ima jednog. Pogrešno izvođenje u URL-u provereno je HTTP-om, što nije ista provera kao drugi nastavnik. |
| Student ne vidi nacrt u listi | Samo postojeći test ST-007 liste nad zasebnim `InMemoryActivityStore`. Nema povezane studentske liste koja čita ST-011 skladište. Nije potvrđena celovita integracija ovog kriterijuma. |
| Student ne otvara nacrt preko ID-ja | Da za novi ST-011 GET: stvarni studentov zahtev vraća 404 nad istim zapisom koji nastavnik menja. Stara ST-007 direktna veza ima zasebno testirano pravilo nad drugim skladištem. |
| Student ne može predati rad za nacrt | Pravilo ST-012 provereno izolovanim testom; nema adaptera `IAssignmentReader` nad ST-011 skladištem niti HTTP ulaza za predaju. Trenutno ne postoji put da student preda tom zapisu, ali to nije dokaz povezane zabrane predaje. Integracija ostaje otvorena. |
| Odbijena/neuspešna izmena ne menja sačuvane podatke | Nevažeći naziv i studentski pristup: stvarni HTTP zahtevi i ponovno čitanje. Ostale zabrane, otkazivanje i konflikti: integracioni testovi. Veštački kvar upisa: izolovani test sa portom koji vraća neuspeh; prethodni stvarni zapis ostaje isti. |

**Reprodukovana greška:** objava pročita stari nacrt, zastane na proveri prava, izmena uspešno sačuva nov zapis, a objava potom bezuslovno vrati stari zapis u skladište i izgubi izmene. Dva regresiona testa su pala pre ispravke: gubitak novih podataka i objava uprkos tome što je poslednja izmena obrisala obavezna polja za objavu. Dodatno je proverena opasna trka između provere Draft statusa i zamene zapisa; sada su provera i zamena pod istom zaštitom kao objava.

Konačna provera posle ispravke: `dotnet build Solution.sln --configuration Release` uspešan sa 0 grešaka i 2 postojeća upozorenja; `dotnet test Solution.sln --configuration Release`: **1147 uspešnih, 3 preskočena, 0 neuspešnih, ukupno 1150**. Ponovljeni HTTP scenario je prošao: POST/GET/PUT/GET, isti ID i izvođenje, Draft, studentov GET/PUT vraća 404 nad istim zapisom, neispravan naslov vraća 400 bez promene podataka, bez prijave 401. `git diff --check` je prošao. Za demonstraciju konkurentnosti koristi klasu `AssignmentDraftPublicationConcurrencyTests`; nema potrebe uvoditi novi HTTP endpoint objave samo radi demonstracije US-02.

## Ručna demonstracija, korak po korak

Iz korena repozitorijuma, u prvom terminalu:

```sh
dotnet run --project src/Api --configuration Release --no-launch-profile -- --environment KT1 --urls http://127.0.0.1:5087
```

U drugom terminalu napravi nacrt:

```sh
curl -i -X POST http://127.0.0.1:5087/api/offerings/11111111-1111-1111-1111-111111111111/assignments \
  -H 'X-Demo-UserId: 33333333-3333-3333-3333-333333333333' \
  -H 'Content-Type: application/json' \
  -d '{"title":"Prvi domaci"}'
```

Očekuj 201. Kopiraj samo dobijeni `assignmentId` u promenljivu (zameni tekst ispod):

```sh
draft_id='OVDE-NALEPI-DOBIJENI-ID'
draft_url="http://127.0.0.1:5087/api/offerings/11111111-1111-1111-1111-111111111111/assignments/$draft_id/draft"
curl -i "$draft_url" -H 'X-Demo-UserId: 33333333-3333-3333-3333-333333333333'
```

Očekuj 200, prvobitni naziv i `status: "Draft"`. Zatim izmeni isti nacrt:

```sh
curl -i -X PUT "$draft_url" \
  -H 'X-Demo-UserId: 33333333-3333-3333-3333-333333333333' \
  -H 'Content-Type: application/json' \
  -d '{"title":"Dopunjen domaci","description":"Novi opis","instructions":null,"deadline":null}'
curl -i "$draft_url" -H 'X-Demo-UserId: 33333333-3333-3333-3333-333333333333'
```

Oba odgovora treba da imaju nove podatke, isti `id`, isto `courseOfferingId` i `Draft`. Izostavljanje roka i uputstva je dozvoljeno za nacrt.

Proveri da odbijena izmena ne kvari prethodni zapis:

```sh
curl -i -X PUT "$draft_url" \
  -H 'X-Demo-UserId: 33333333-3333-3333-3333-333333333333' \
  -H 'Content-Type: application/json' \
  -d '{"title":" ","description":"Ovo ne sme da se sacuva"}'
curl -i "$draft_url" -H 'X-Demo-UserId: 33333333-3333-3333-3333-333333333333'
```

PUT vraća 400, a GET ponovo vraća `Dopunjen domaci` i `Novi opis`.

Proveri studentski direktan pristup i izmenu:

```sh
curl -i "$draft_url" -H 'X-Demo-UserId: aaaaaaaa-0000-0000-0000-000000000001'
curl -i -X PUT "$draft_url" \
  -H 'X-Demo-UserId: aaaaaaaa-0000-0000-0000-000000000001' \
  -H 'Content-Type: application/json' -d '{"title":"Nedozvoljeno"}'
curl -i "$draft_url"
```

Prva dva vraćaju 404, poslednji 401. Odbijanje nastavnika drugog izvođenja demonstrira automatizovani test `UnauthorizedUser_CannotReadOrEdit` sa `Teacher, false`; postojeći KT1 demo ima samo jednog nastavnika, pa se za demonstraciju ne dodaje nova lažna uloga u produkcijski kod.

Studentsku listu, postojeću direktnu vezu i zabranu predaje za nacrt demonstriraj kroz postojeće ulazne tačke u testovima (još nemaju zajednički povezanu HTTP demonstraciju sa ST-011):

```sh
dotnet test Solution.sln --configuration Release
```

Komanda izvršava i `OpenTaskLinkReaderTests`, `CheckContentAccessHandlerTests`, `SubmitWorkHandlerTests`, `AssignmentDraftHandlerTests` i četiri testa iz `AssignmentDraftPublicationConcurrencyTests`. U ovom repozitorijumu probni poziv sa `--filter` izvršio je ceo skup, pa se za ponovljivu demonstraciju navodi proverena komanda za sve testove.

Četiri testa konkurentnosti pokazuju: izmena se sačuva dok objava čeka; objava završi pre upisa izmene; izmena obriše podatke potrebne objavi dok objava čeka; 50 paralelnih pokušaja. Posle ispravke nijedan uspešan upis izmene ne nestaje, objavljen zapis se ne vraća u Draft i objava ne koristi zastarele podatke.

Zaustavi API sa Ctrl+C. Posle ponovnog pokretanja prethodni ID više ne postoji jer se podaci čuvaju samo u memoriji.

## Predlog commit poruke

```text
feat(st-011): omogući otvaranje i bezbednu izmenu nacrta zadatka
```

## Predlog PR opisa

```text
ST-011 / US-02 — Čuvanje individualnog zadatka kao nacrta

Nastavnik može da otvori i izmeni sačuvani nacrt kroz GET/PUT API.
Server proverava identitet i angažovanje nad izvođenjem sačuvanog zadatka.
Izmena zadržava ID, izvođenje i Draft. Odbijanje, nevažeći podaci,
otkazivanje i neuspeh čuvanja ne menjaju prethodno sačuvani zapis.
Koriste se postojeća pravila nacrta i Result. Čuvanje ostaje memorijsko.

Zahtevi su iz ranije sačuvanog timskog backloga; Tapiz trenutno nije
dostupan i aktuelna kartica nije proverena. Poslovna pravila nisu proširena.

Provere: Release build uspešan (2 postojeća upozorenja); Release testovi: 1147 uspešnih,
3 preskočena, 0 neuspešnih. Proveren stvarni HTTP tok kreiranja,
čitanja, izmene i odbijanja neovlašćenih/neispravnih zahteva.

Postojeći testovi potvrđuju skrivanje nacrta u ST-007 pregledu,
odbijanje direktnog studentskog pristupa i odbijanje predaje u ST-012.
Njihovi adapteri još nisu povezani sa ST-011 skladištem; ne tvrdi se
da je završena celovita integracija predaje/studentskog pregleda.
Otvoren je dogovor o nullable roku u AssignmentInfo i povezivanju adaptera.
Konkurentna objava i izmena su usklađene u memorijskom ST-011 skladištu
preko dodatnog porta za atomsku objavu; proverena su oba redosleda.
Za druge repozitorijume bez tog porta ostaje postojeći rezervni tok.
Postojeći ugovori drugih timova nisu menjani. US-11 nije obuhvaćen.
```
