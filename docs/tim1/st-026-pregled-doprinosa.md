# ST-026 — Pregled doprinosa (Read i prikaz)

Tim 1 · ST-026 · stanje dokumenta: 2026-12-05

Dokument opisuje samo deo **Read i prikaz** zahteva ST-026 („Evidencija individualnog doprinosa”). Ostale delove rade drugi članovi tima; ovde se pominju samo tamo gde se dodiruju sa pregledom. Tekst zahteva ST-026 nije u repozitorijumu (u `docs/requirements/ST-INDEX.md` postoji samo naslov), pa su priče i kriterijumi u nastavku formulisani prema ponašanju koda i dijagramima tima. Gde se oslanjaju na pretpostavku, to je navedeno u delu „Otvorena pitanja”.

## 1. Granica odgovornosti

| Deo ST-026 | Gde je u kodu |
| --- | --- |
| Create (unos doprinosa) i model doprinosa | `src/Domain/Models` (`Contribution`, `ContributionRevision`, `Evidence`) |
| **Read i prikaz** | ovaj dokument |
| Update i Delete | `ContributionOperations` |
| Potvrda i vraćanje na dopunu (nastavnik) | `ContributionReviewHandler` i rute `POST /contributions/{id}/confirm`, `/return` (ovde nisu menjani) |

Šta ovaj deo radi:

- vraća listu doprinosa i detalje jednog doprinosa (trenutna verzija, dokazi, istorija verzija) onome ko sme da ih vidi;
- na jednom mestu odlučuje ko sme da vidi koji doprinos (odeljak 5);
- izlaže pregled kroz API (`GET /contributions`, `GET /contributions/{id}`) i kroz konzolni prikaz (`st-026`).

Šta ovaj deo ne radi: ne menja doprinose; ne definiše zaduženja (ST-025), tim i faze (ST-021, ST-024) ni prijavu (ST-002); nema trajno skladište (podaci su u memoriji).

## 2. Korisničke priče i kriterijumi prihvatanja

Svaki kriterijum ima test koji ga proverava. Imena testova su iz `tests/Tests`.

### Priča 1 — Pregled sopstvenih doprinosa

Kao student želim da vidim listu svojih doprinosa sa zaduženjem, fazom, stanjem i vremenom poslednje izmene, kako bih znao šta sam podneo i šta čeka dopunu.

| Kriterijum | Gde je urađeno i koji test ga proverava |
| --- | --- |
| 1. Student vidi samo doprinose čiji je autor. | `ContributionReadService.List` čita `GetByAuthor` i filtrira pravom pristupa. `List_Student_VracaSamoSopstveneDoprinose`, `List_Student_CitaSamoSopstveneDoprinose_NeCitaSve`, `Student_Lista_SadrziSamoSopstveneDoprinose` (API). |
| 2. Lista je poređana od najnovije izmene. | `List_SortiraOdNajnovijeIzmene`. |
| 3. Stavka nosi ID, zaduženje, fazu, stanje (Podnet, Vraćen na dopunu, Potvrđen), vreme kreiranja i poslednje izmene. | `ContributionSummaryDto`. `GetDetails_VracenNaDopunu_PrikazujeStanje`, `PrintList_SaDoprinosima_PrikazujeSkraceneIdIStanje`. |
| 4. Student bez doprinosa dobija uspeh sa praznom listom, ne grešku. | `List_StudentBezDoprinosa_VracaUspehSaPraznomListom`, `PrintList_Prazna_IspisujePoruku`. |
| 5. Bez prijave nema podataka (401). | `BezSesije_Vraca401`, `NepoznatToken_Vraca401`, `UserIdIUlogaUQueryStringu_BezSesije_Vraca401`, `SamoDemoZaglavlje_BezSesije_Vraca401`, `List_BezKorisnika_VracaGreskuKorisnikObavezan`. |
| 6. Student ne može da se predstavi kao drugi korisnik ili kao nastavnik. Parametri `userId` i `role` iz zahteva se ne čitaju. | `Student_LazniIdIUlogaNastavnikaUQueryStringu_SeIgnorisu`, `Student_LazanIdIUlogaUZaglavljima_SeIgnorisu`. |

### Priča 2 — Detalji doprinosa i istorija verzija

Kao student želim da otvorim jedan svoj doprinos i vidim trenutnu verziju, dokaze i raniju istoriju sa napomenom nastavnika, kako bih mogao da ga dopunim.

| Kriterijum | Gde je urađeno i koji test ga proverava |
| --- | --- |
| 1. Detalji sadrže trenutnu verziju (opis, dokazi, napomena) i sve ranije verzije. | `ContributionDetailsDto`. `GetDetails_SopstveniDoprinos_VracaDetalje`, `GetDetails_PosleDopune_CuvaRanijuVerziju`, `Student_OtvaraSopstveniDoprinos_Vraca200`, `PrintDetails_SaIstorijom_IspisujeObeVerzije`. |
| 2. Dokaz je prikazan kao veza ili kao datoteka. | `GetDetails_Dokaz_PrikazujeVezuIliDatoteku`. |
| 3. Prikazuju se stanje i napomena nastavnika posle potvrde ili vraćanja na dopunu. | `GetDetails_VracenNaDopunu_PrikazujeStanje`, `GetDetails_Potvrdjen_PrikazujeStanjeINapomenu`. |
| 4. Tuđi i nepostojeći doprinos daju isti odgovor (isti kod greške, 404, ista poruka), pa se ne može proveriti da li tuđi zapis postoji. | `GetDetails_NepostojeciITudji_ImajuIstiKodGreske`, `Student_TudjiINepostojeciDoprinos_ImajuIstiOdgovor`, `Student_OtvaraTudjiDoprinos_Vraca404`, `MessageFor_NijeDostupan_NeOtkrivaDaLiDoprinosPostoji`. |

### Priča 3 — Pregled doprinosa za nastavno osoblje

Kao nastavnik ili asistent želim da vidim doprinose izvođenja na kojima sam angažovan, kako bih mogao da ih pregledam.

| Kriterijum | Gde je urađeno i koji test ga proverava |
| --- | --- |
| 1. Osoblje vidi doprinose svih studenata, ali samo za izvođenja na kojima je trenutno angažovano. | `List_Nastavnik_VidiDoprinoseSvogIzvodjenja`, `List_Nastavnik_NeVidiDoprinoseDrugogIzvodjenja`, `Nastavnik_Lista_SadrziSamoDoprinoseIzvodjenjaNaKojimaJeAngazovan`, `Asistentkinja_SamoNaOib_VidiOibAliNeIErs`. |
| 2. Detalje tuđeg doprinosa može da otvori samo osoblje tog izvođenja. | `GetDetails_Nastavnik_MozeDaOtvoriTudjiDoprinosSvogIzvodjenja`, `GetDetails_NastavnikDrugogIzvodjenja_VracaNijeDostupan`, `Nastavnik_OtvaraDoprinosIzvodjenjaNaKomeNijeAngazovan_Vraca404`. |
| 3. Pravo proizlazi iz stvarnog angažovanja (US-7.2), ne iz uloge u zahtevu. Angažovanje sa nepoznatom odgovornošću se ne računa. | `ResolveAsync_ActiveEngagement_TeachesThatOffering`, `ResolveAsync_UnknownResponsibility_IsIgnored`, `ResolveAsync_AsksEngagementsOfThatUserOnly`, `Student_LazniIdIUlogaNastavnikaUQueryStringu_SeIgnorisu`. |
| 4. Ako se zaduženje doprinosa ne može povezati sa izvođenjem, osoblje ga ne vidi, a autor ga i dalje vidi. | `List_ZaduzenjeBezPoznatogIzvodjenja_OsobljeNeVidi_AliAutorVidi`, `GetDetails_ZaduzenjeBezPoznatogIzvodjenja_OsobljeDobijaNijeDostupan`, `Nastavnik_DoprinosBezPoznatogIzvodjenja_Vraca404`. |

### Zajednički kriterijumi (arhitektura)

| Kriterijum | Gde je urađeno i koji test ga proverava |
| --- | --- |
| Servis za pregled zavisi samo od apstrakcija; slojevi poštuju smer zavisnosti. | `ContributionReadService_ZaviSiSamoOdApstrakcija`, `Domain_NemaProjektneZavisnosti`, `Application_NeZavisiOdInfrastruktureApiJaIKonzole`, `Infrastructure_NeZavisiOdApiJaIKonzole`. |
| Neuspeh nosi kod greške i bezbedan prazan objekat, ne `null` i ne izuzetak. | `List_KorisnikSaPraznimId_VracaGreskuKorisnikObavezanIPraznuListu`, `GetDetails_NepostojeciId_VracaNijeDostupanSaPraznimDetaljima`. |

## 3. Slučajevi upotrebe

**UC-1 Pregled liste doprinosa** (student, nastavnik, asistent)

1. Korisnik šalje `GET /contributions` sa tokenom sesije.
2. Api proverava sesiju. Bez važeće sesije vraća 401 (alternativni tok A).
3. `ViewerResolver` pravi `ContributionViewer` iz ID-a iz sesije i iz aktivnih angažovanja tog korisnika.
4. `ContributionReadService.List` bira kandidate (osoblje: svi doprinosi; ostali: samo sopstveni) i zadržava one koje `CanView` dozvoljava.
5. Api vraća 200 sa listom, najnovija izmena prva. Lista može biti prazna.

**UC-2 Detalji doprinosa**

1. Korisnik šalje `GET /contributions/{id}` sa tokenom sesije.
2. Koraci 2 i 3 kao u UC-1.
3. `ContributionReadService.GetDetails` nalazi doprinos i proverava `CanView`.
4. Api vraća 200 sa trenutnom verzijom, dokazima i istorijom verzija.
5. Alternativni tok B: doprinos ne postoji ili korisnik nema pravo nad njim. Rezultat je isti kod `doprinos.nije_dostupan` i isti odgovor 404.

**Alternativni tok A (bez prijave):** 401, bez podataka, bez obzira na `userId`, `role` ili `X-Demo-UserId` u zahtevu.

## 4. Arhitektura i tok

Dijagrami tima (arhitektura i DFD za ST-025 i ST-026) su u `docs/tim1/` na grani ST-025 i ovde se ne dupliraju. Pregled odgovara procesima 2.0 („sopstveni zapis i stanje”) i 3.0 (pregled nastavnika) iz DFD-a.

| Sloj | Šta pripada ovom delu |
| --- | --- |
| Domain | postojeći model (`Contribution`, `ContributionRevision`, `Evidence`, `ContributionStatus`) i zajednički `Result<T>` iz `Domain.Common` |
| Application | `IContributionReadService` i `ContributionReadService`, `ContributionViewer`, `ViewerResolver`, `ContributionErrorCodes`, DTO-i, portovi `IContributionReader` (postojeći) i `IContributionOfferingReader` (novi, privremen) |
| Infrastructure | `InMemoryContributionReader`, `InMemoryContributionOfferingReader`, `DemoContributions` |
| Api | `ContributionEndpoints`, `ContributionServiceCollectionExtensions` (composition root za HTTP) |
| ConsoleUi | `ContributionPrinter`, `Scenarios/St026Scenario` (composition root za konzolu) |

```mermaid
sequenceDiagram
    actor K as Korisnik
    participant A as Api (ContributionEndpoints)
    participant V as ViewerResolver
    participant E as IStaffOfferingsReader (US-7.2)
    participant S as ContributionReadService
    participant R as IContributionReader
    participant O as IContributionOfferingReader

    K->>A: GET /contributions/{id}, Authorization: Bearer token
    alt nema važeće sesije
        A-->>K: 401
    else sesija važi
        A->>V: ResolveAsync(ID iz sesije)
        V->>E: aktivna angažovanja korisnika
        E-->>V: izvođenja i odgovornosti
        V-->>A: ContributionViewer
        A->>S: GetDetails(viewer, id)
        S->>R: GetById(id)
        R-->>S: doprinos ili null
        S->>O: FindOfferingId(zaduženje), samo ako korisnik nije autor
        O-->>S: izvođenje ili null
        alt ne postoji ili nema pravo
            S-->>A: Failure(doprinos.nije_dostupan)
            A-->>K: 404 sa porukom
        else ima pravo
            S-->>A: Success(ContributionDetailsDto)
            A-->>K: 200 JSON
        end
    end
```

Pravila uzora (Logger–Bloger) koja ovaj deo prati: interfejsi u `Application`, konkretne klase u `Infrastructure`, a konkretne klase se biraju samo u composition rootu (`Api`, `ConsoleUi`); servis je `sealed` i dobija zavisnosti kroz konstruktor kao interfejse; neuspeh je `Result` sa kodom greške, a DTO-i su klase sa praznim konstruktorom za bezbedan prazan objekat; servis se testira sa Moq portovima, a `LayeringTests` proveravaju smer zavisnosti. Obrazloženje i alternative su u [ADR-0007](../adr/0007-st-026-pregled-doprinosa.md).

## 5. Pravila pristupa

Odluka je na jednom mestu: `ContributionReadService.CanView`.

| Ko pregleda | Lista | Detalji |
| --- | --- | --- |
| Student ili korisnik bez angažovanja | samo doprinosi kojima je autor | samo sopstveni; tuđi i nepostojeći daju 404 |
| Nastavnik ili asistent (aktivno angažovanje, odgovornost različita od `Unknown`) | sopstveni i doprinosi zaduženja koja pripadaju izvođenjima na kojima je angažovan | isto |
| Bilo ko, kada se zaduženje ne može povezati sa izvođenjem | autor vidi, osoblje ne vidi | isto |
| Bez prijave | 401 | 401 |

Identitet dolazi isključivo iz tokena sesije (`Authorization: Bearer <token>`). `userId` i `role` se ne čitaju ni iz query-ja, ni iz tela, ni iz zaglavlja. Zaglavlje `X-Demo-UserId` ne otvara ove rute.

## 6. Ugovori

### 6.1 Application

```csharp
public interface IContributionReadService
{
    Result<IReadOnlyList<ContributionSummaryDto>> List(ContributionViewer viewer);
    Result<ContributionDetailsDto> GetDetails(ContributionViewer viewer, Guid contributionId);
}
```

`Result<T>` je `Domain.Common.Result<T>` (ADR-0006). `Error` je kod greške, a pri neuspehu `Value` je bezbedan prazan objekat, ne `null`.

`ContributionViewer` (`UserId`, `TeachingOfferingIds`, `IsTeachingStaff`, `Teaches(offeringId)`, `ContributionViewer.Student(userId)`) pravi samo server, preko `ViewerResolver.ResolveAsync(userId)`.

| Kod greške | Značenje | HTTP | Poruka |
| --- | --- | --- | --- |
| `doprinos.korisnik_obavezan` | nema prijavljenog korisnika (prazan ID) | 401 | Za pregled doprinosa potrebna je prijava. |
| `doprinos.nije_dostupan` | doprinos ne postoji ili korisnik nema pravo nad njim (namerno isti kod) | 404 | Doprinos ne postoji ili nemate pravo pristupa. |
| ostalo | neočekivana greška | 400 | Pregled doprinosa nije uspeo. |

| DTO | Polja |
| --- | --- |
| `ContributionSummaryDto` | `Id`, `IdTask`, `AuthorId`, `PhaseId`, `Status`, `CreatedAt`, `LastChangedAt` |
| `ContributionDetailsDto` | polja liste, plus `CurrentRevision` i `History` |
| `ContributionRevisionDto` | `RevisionNumber`, `Description`, `CreatedAt`, `ReviewerNote`, `Evidence` |
| `EvidenceDto` | `Id`, `Kind` (`Veza` ili `Datoteka`), `Value`, `AddedAt` |

Portovi: `IContributionReader` (`GetById`, `GetByAuthor`, `GetAll`; postojeći, ne proverava prava) i `IContributionOfferingReader.FindOfferingId(taskId)` (novi: kom izvođenju pripada zaduženje; do ST-025 ga zamenjuje demo adapter).

### 6.2 HTTP

| Metoda i ruta | 200 | Greške |
| --- | --- | --- |
| `GET /contributions` | niz `ContributionSummaryDto` (može biti prazan) | 401 |
| `GET /contributions/{id}` (`id` je GUID) | `ContributionDetailsDto` | 401; 404 `{"error":"Doprinos ne postoji ili nemate pravo pristupa."}` |

`id` koji nije GUID ne poklapa rutu pa je odgovor 404. Rute `POST /contributions/{id}/confirm` i `/return` pripadaju delu potvrde i vraćanja na dopunu i u ovoj izmeni nisu menjane: i dalje primaju `userId` i `role` iz query-ja i ne traže sesiju. Tek kad se one prebace na sesiju i na `ContributionViewer` (isti `ViewerResolver`), ceo `/contributions` je zaštićen.

Primer odgovora (polja su camelCase; `status` je `Podnet`, `Vraćen na dopunu` ili `Potvrđen`):

```json
{
  "id": "176bb787-15b9-4297-98cc-6e7904994254",
  "idTask": "bbbb0003-0000-0000-0000-000000000003",
  "authorId": "aaaaaaaa-0000-0000-0000-000000000001",
  "phaseId": "cccc0002-0000-0000-0000-000000000002",
  "status": "Podnet",
  "createdAt": "2026-12-04T23:17:42.4198274+01:00",
  "lastChangedAt": "2026-12-04T23:17:42.4203932+01:00",
  "currentRevision": {
    "revisionNumber": 2,
    "description": "Radio na prikazu liste i detalja doprinosa.",
    "createdAt": "2026-12-04T23:17:42.4203576+01:00",
    "reviewerNote": "",
    "evidence": [
      { "id": "670d90d6-4755-4573-8569-d45af2643335", "kind": "Veza",
        "value": "https://example.com/dokaz", "addedAt": "2026-12-04T23:17:42.4202251+01:00" }
    ]
  },
  "history": [
    { "revisionNumber": 1, "description": "Radio na prikazu.", "reviewerNote": "Dopuni opis konkretnim zadacima.", "evidence": [] },
    { "revisionNumber": 2, "description": "Radio na prikazu liste i detalja doprinosa.", "reviewerNote": "", "evidence": [ "..." ] }
  ]
}
```

(U `history` su radi preglednosti izostavljena vremena i dokazi druge verzije; stvarni odgovor ih sadrži.)

## 7. Pokretanje i provera

Iz korena repozitorijuma:

```powershell
dotnet build Solution.sln --configuration Release
dotnet test Solution.sln --configuration Release
dotnet test Solution.sln --configuration Release --filter "FullyQualifiedName~Contribution|FullyQualifiedName~Evidence|FullyQualifiedName~Viewer|FullyQualifiedName~LayeringTests"
```

| Klasa testova | Šta proverava |
| --- | --- |
| `Tests.Application.ContributionReadServiceTests` | prava pristupa i ishodi servisa; Moq portovi, `Verify` da student ne čita sve doprinose |
| `Tests.Application.ViewerResolverTests`, `ContributionViewerTests` | kako se `ContributionViewer` pravi iz angažovanja |
| `Tests.Application.ContributionErrorCodesTests` | kodovi i poruke; poruka ne otkriva da li tuđi doprinos postoji |
| `Tests.Api.ContributionEndpointsTests` | stvarni Api u okruženju `Testing`: 401, 404, lažni parametri, nastavnik, asistentkinja |
| `Tests.Architecture.LayeringTests` | smer zavisnosti slojeva |
| `Tests.ContributionPrinterTests` | konzolni prikaz |

`LayeringTests` proveravaju ceo repozitorijum, ne samo ST-026: ako drugi tim naruši smer zavisnosti, pada i ovaj test.

## 8. Demonstracija

**Konzola** (bez prijave; ko gleda zadaje se u kodu, a `ContributionViewer` pravi isti `ViewerResolver` kao u Api-ju):

```powershell
dotnet run --project src/ConsoleUi --configuration Release -- st-026
```

Očekivano: lista demo studenta (3 doprinosa), detalji doprinosa „Radio na prikazu” sa dve verzije (prva sa napomenom nastavnika), lista demo nastavnika (4 doprinosa, ERS i OIB) i lista demo asistentkinje (1 doprinos, samo OIB). ID-evi i vremena se razlikuju pri svakom pokretanju.

**Api** (demo tokeni postoje samo u okruženju `Development`):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/Api --configuration Release
```

U logu potražiti redove „Demo token sesije studenta / nastavnika / asistentkinje (samo Development)”. Tokeni su slučajni pri svakom pokretanju i ne čuvaju se u repozitorijumu. Zatim (u PowerShellu koristiti `curl.exe`, jer je `curl` alias):

```powershell
curl.exe -i http://localhost:PORT/contributions
curl.exe -H "Authorization: Bearer TOKEN_STUDENTA" http://localhost:PORT/contributions
```

| # | Zahtev | Očekivano |
| --- | --- | --- |
| 1 | `GET /contributions` bez zaglavlja | 401 |
| 2 | isto, ali sa `?userId=aaaaaaaa-0000-0000-0000-000000000002&role=Teacher` | i dalje 401 |
| 3 | `GET /contributions` sa tokenom studenta | 200, 3 doprinosa, svi sa autorom demo studenta |
| 4 | `GET /contributions/{id}` za doprinos sa zaduženjem `bbbb0003-…` (token studenta) | 200, `history` ima 2 verzije |
| 5 | `GET /contributions/{id}` za doprinos čiji je autor `aaaaaaaa-0000-0000-0000-000000000009` (ID uzeti iz liste nastavnika), token studenta | 404 sa porukom „Doprinos ne postoji ili nemate pravo pristupa.” |
| 6 | `GET /contributions/11111111-2222-3333-4444-555555555555`, token studenta | isti 404 i ista poruka kao u koraku 5 |
| 7 | korak 3 sa dodatim `?userId=aaaaaaaa-0000-0000-0000-000000000002&role=Teacher` | i dalje samo 3 sopstvena doprinosa |
| 8 | `GET /contributions` sa tokenom nastavnika | 200, 4 doprinosa |
| 9 | `GET /contributions` sa tokenom asistentkinje | 200, 1 doprinos (samo OIB) |

## 9. Poznata ograničenja i otvorena pitanja

Ništa od ovoga nije odlučeno kao poslovno pravilo; navedeno je kako kod trenutno radi.

| # | Tema | Trenutno ponašanje | Ko odlučuje |
| --- | --- | --- | --- |
| 1 | Da li član tima vidi doprinose drugih članova svog tima? | Ne. Vide ih samo autor i osoblje izvođenja. DFD tima prikazuje studentu „sopstveni zapis i stanje”. | tim 1, prema specifikaciji ST-026 |
| 2 | Da li asistent sme samo da vidi ili i da pregleda (potvrda, vraćanje)? | Pregled je dozvoljen svakom aktivnom angažovanju sa odgovornošću različitom od `Unknown`. | tim 1 |
| 3 | Stanje `Potvrđen` | Kod ga ima (`ContributionStatus.Potvrdjen`). Arhitektura tima navodi samo Podnet i Vraćen na dopunu. | tim 1 |
| 4 | Veza zaduženje → izvođenje | Privremeni `InMemoryContributionOfferingReader` sa demo vezama. Dijagram tima ne prikazuje gde se čuva izvođenje: `TeamTask` ima `TeamId`, a članstvo tima i faze dolaze iz ST-021 i ST-024. Odakle se izvođenje dobija, još nije dogovoreno. Dok se veza ne uvede, osoblje ne vidi ništa (zatvoreno po defaultu), a autor vidi svoje. | tim 1 i timovi ST-021, ST-024, ST-025 |
| 5 | Tip ID-ja | `Guid` za sve ID-eve (dogovor tima). Zaduženja iz ST-025 moraju imati `Guid` ID da bi veza radila. | ST-025 |
| 6 | Demo podaci | `AddContributions()` puni memoriju demo doprinosima u svim okruženjima. Nije opasno dok prijave van `Development` nema, ali pre stvarnog skladišta seme može da se ograniči na `Development` i `KT1`. | tim 1 |
| 7 | Vreme | Domain koristi `DateTime.Now`, pa JSON nosi lokalni pomak (`+01:00`). Da li treba UTC, odlučuje tim. | tim 1 |
| 8 | `null` u portovima | `IContributionReader.GetById` i `IContributionOfferingReader.FindOfferingId` vraćaju `null` kada zapis ne postoji. Servis to pretvara u `Result`. Uzor izbegava `null`, pa je to kandidat za zajedničku izmenu portova. | tim 1 |
| 9 | Tri vrste `Result` u repozitorijumu | Pregled koristi `Domain.Common.Result<T>` (ADR-0006). `ReviewResult` još nije `Result`, a njegove rute nemaju prijavu. Izbor jednog tipa za ceo projekat je odluka svih timova. | svi timovi |
| 10 | Konkurentnost | Memorijsko skladište deli iste objekte `Contribution`; izmena i čitanje u isto vreme nisu atomski. Postaje relevantno uvođenjem pravog skladišta. | tim 1 |
| 11 | Nema paginacije ni filtera | Lista vraća sve vidljive doprinose. Nema zahteva koji to traži. | tim 1 |

## 10. Integracija sa drugim delovima

- **Domain (Create, Update, Delete).** Pregled pretpostavlja da su ID-evi doprinosa, verzija i dokaza, kao i autor, zaduženje i faza, `Guid` (isti tip kao identitet iz sesije). Ta promena domena nije deo ove izmene; pretpostavlja se da je već u repozitorijumu.
- **Potvrda i vraćanje na dopunu.** `ContributionReviewHandler`, `ReviewResult`, `Viewer` (uloga `Student`/`Teacher`) i POST rute nisu menjani. Dok se ne prebace na sesiju i na pravo po izvođenju (`ViewerResolver`, `IContributionOfferingReader`), potvrda i vraćanje na dopunu su bez prijave, a uloga se čita iz zahteva.
- **ST-025.** Očekuje se prava implementacija `IContributionOfferingReader` (zaduženje → tim → izvođenje) i `Guid` ID zaduženja.
- **ST-007 (tim 2).** Pregled samo čita `IStaffOfferingsReader.ListActiveForUserAsync` (US-7.2). Njihovi ugovori nisu menjani.
- **Uklonjeno.** `ContributionQueries` i njegovi testovi, zamenjeni servisom `ContributionReadService`.

## 11. Dokumenti

- [ADR-0007: Pregled doprinosa (ST-026)](../adr/0007-st-026-pregled-doprinosa.md)
- [ADR-0006: Result umesto izuzetaka](../adr/0006-result-umesto-izuzetaka.md)
