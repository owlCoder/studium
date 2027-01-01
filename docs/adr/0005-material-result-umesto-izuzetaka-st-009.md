# ADR-0005: MaterialResult umesto izuzetaka u ST-009

- **Status:** Predložen
- **Datum:** 2026-11-30
- **Vlasnici:** tim 7, ST-009 (prvi deo: US-04, US-07)
- **Pogođene projektne celine:** ST-009 (`Application.Materials`, `Domain.Materials`, `Infrastructure.Materials`, `Api.Materials`, `ConsoleUi.Materials`)

## Kontekst

Tim je dobio pravilo da se u kodu ne koriste izuzeci za prijavu grešaka, već da se greške vraćaju kroz `Result<TValue>`, po uzoru na referentni projekat (Logger-Bloger).

Do sada je ST-009 greške prijavljivao na više načina istovremeno:

- izuzeci: `MaterialAccessDeniedException`, `AttachmentRejectedException`, `ArgumentException`, `InvalidOperationException`;
- posebne povratne vrednosti: `null`, `false`, enum ishoda (`RemoveMaterialAttachmentOutcome`, `PublishMaterialOutcome`).

Pozivaoci (API, konzola) su zato morali da kombinuju provere povratne vrednosti i `try/catch` blokove, a iz potpisa metode nije se videlo koje greške su moguće.

## Odluka

### Tipovi

U `src/Application/Materials/Results/` (namespace `Application.Materials`) uvode se:

| Tip | Namena |
| --- | --- |
| `MaterialResult<TValue>` | `IsSuccess`, `IsFailure`, `Value`, `Error`; fabrike `Success(value)` i `Failure(code, message, fallback)` |
| `MaterialResult` | isto bez vrednosti |
| `MaterialError` | `Code` i `Message`; kod uspeha oba su prazan string, nikad `null` |
| `Unit` | zamena za `void` (`MaterialResult<Unit>`) |

- `Failure` uvek dobija **fallback** vrednost (prazan objekat odgovarajućeg tipa), pa `Value` nikad nije `null` i čitanje nikad ne baca izuzetak. `Value` se ipak čita tek posle provere `IsSuccess`.
- Tipovi su namerno ograničeni na Materials (ST-009/ST-010). Nisu zajednički ugovor drugih timova.

### Pravila

- Naš kod ne baca izuzetke za očekivane greške (validacija, zabranjen pristup, nije pronađeno, duplikat, otkazivanje). Umesto `throw` vraća se `Failure`.
- `ArgumentNullException.ThrowIfNull` čuvari se uklanjaju. Oslanjamo se na nullable reference types (`<Nullable>enable</Nullable>`).
- `try/catch` je dozvoljen samo na granici prema kodu koji baca izuzetke (.NET, disk, delovi ST-009 koji još nisu prebačeni). Izuzetak se tamo hvata odmah i pretvara u `Failure`.
- Po uzoru na referentni projekat, Domain modeli ne vraćaju `MaterialResult`, jer Domain ne sme da referencira Application. Zato se **validacija seli iz Domain modela u handlere**, a modeli postaju klase sa podacima i dobijaju prazan konstruktor za fallback. Nijedno poslovno pravilo ne sme da nestane.
- Poruke grešaka ostaju iste kao u ranijim izuzecima.
- Redosled provera u handlerima se ne menja (npr. pristup pre provere podataka).

### Kodovi grešaka

Kod je string oblika `oblast.razlog`. Pozivalac odlučuje na osnovu koda, a korisniku prikazuje poruku.

| Kod | Značenje | HTTP |
| --- | --- | --- |
| `materijal.nije_pronadjen` | materijal ne postoji (US-11, US-12: ili za studenta nije objavljen; i ST-010 US-06) | 404 |
| `materijal.pristup_odbijen` | korisnik nije nastavno osoblje izvođenja (US-10, US-11: nije aktivan student izvođenja; i ST-010 US-06) | 403 |
| `materijal.validacija` | neispravni podaci materijala | 400 |
| `materijal.nije_nacrt` | US-08, objava materijala koji je već objavljen (nacrt i povučen materijal smeju da se objave, US-09) | otvoreno pitanje (400/409) |
| `materijal.nedostaju_datoteke` | US-08, objava odbijena jer nekom prilogu nedostaje sačuvana datoteka; poruka navodi nazive tih priloga | otvoreno pitanje (400/409) |
| `materijal.nije_objavljen` | US-09, povlačenje materijala koji nije objavljen (nacrt ili već povučen) | — (objava i povlačenje još nemaju endpoint; isto otvoreno pitanje kao `materijal.nije_nacrt`) |
| `materijal.duplikat` | materijal sa istim id već postoji | 400 |
| `materijal.zastarela_verzija` | US-02, US-08, US-09 i ST-010 US-06, drugi zahtev je sačuvao materijal posle učitavanja (`Material.Version`), pa se izmena ne čuva | 409 |
| `materijal.na_granici_nivoa` | ST-010 US-09, materijal je već prvi (pomeranje gore) ili poslednji (pomeranje dole) na svom nivou, pa se redosled ne menja | 409 |
| `prilog.nije_pronadjen` | prilog ne postoji ili pripada drugom materijalu | 404 |
| `prilog.validacija` | nedostaje naziv, tip ili datoteka | 400 |
| `prilog.tip_nije_dozvoljen` | US-05, nedozvoljen tip (ranije `AttachmentRejectionReason.UnsupportedType`) | 400 |
| `prilog.prevelik` | US-05, prevelika datoteka (ranije `AttachmentRejectionReason.TooLarge`) | 400 |
| `prilog.duplikat` | prilog sa istim id već postoji | 400 |
| `prilog.sadrzaj_nedostaje` | US-11/US-12, zapis priloga postoji, ali datoteke nema u skladištu | 404 |
| `prilog.citanje_neuspesno` | greška skladišta pri otvaranju datoteke koja postoji (`IOException`, `UnauthorizedAccessException`); US-08, US-11, US-12 | 500 |
| `prilog.cuvanje_neuspesno` | greška skladišta; US-11, konzola: preuzeti prilog nije sačuvan na disku | rezultat po datoteci (US-06) |
| `veza.validacija` | neispravna spoljna veza (US-03) | 400 |
| `veza.duplikat` | veza sa istim id već postoji | 400 |
| `veza.nije_pronadjena` | US-07, veza ne postoji, već je uklonjena ili pripada drugom materijalu | 404 |
| `veza.nije_uneta` | US-03, konzola: korisnik je pritisnuo Enter bez adrese | — (samo konzola) |
| `fascikla.nije_pronadjena` | ST-010 US-03, US-08, US-09 i US-10, fascikla ne postoji; US-02, nadređena fascikla ne postoji (i kada je istovremeni zahtev ukloni pre upisa) ili pripada drugom izvođenju; US-05, isto za fasciklu izabranu pri kreiranju materijala; US-06, odredišna fascikla ne postoji ili pripada drugom izvođenju materijala; US-08, isto za odredište fascikle | 404 |
| `fascikla.pristup_odbijen` | ST-010 US-01, US-03, US-04, US-08, US-09 i US-10, korisnik nije nastavno osoblje izvođenja; struktura za studenta, korisnik nije aktivan student izvođenja | 403 |
| `fascikla.validacija` | ST-010 US-01 i US-03, naziv fascikle nije zadat ili ima samo razmake | 400 |
| `fascikla.naziv_zauzet` | ST-010 US-01, US-03 i US-08 (na novom nivou), druga fascikla sa istim nazivom već postoji na istom nivou | 409 |
| `fascikla.redosled_zauzet` | ST-010 US-01, istovremeni zahtev je zauzeo isto mesto na nivou | 409 |
| `fascikla.nije_prazna` | ST-010 US-10, fascikla ima podfascikle ili materijale (u bilo kom stanju objave), pa se ne uklanja | 409 |
| `fascikla.ciklus` | ST-010 US-08, fascikla se premešta u samu sebe ili u svog potomka, pa se struktura ne menja | 409 |
| `fascikla.na_granici_nivoa` | ST-010 US-09, fascikla je već prva (pomeranje gore) ili poslednja (pomeranje dole) na svom nivou, pa se redosled ne menja | 409 |
| `fascikla.duplikat` | ST-010, fascikla sa istim id već postoji | 400 |
| `izbor.nije_unet` | US-07, konzola: korisnik je pritisnuo Enter bez izbora priloga ili veze; ST-010 US-02, konzola: kraj pregleda strukture bez izbora fascikle za novu podfasciklu, za pomeranje (US-09), za premeštanje (US-08) ili za uklanjanje (US-10); kraj pregleda strukture za studenta | — (samo konzola) |
| `unos.prekinut` | US-01, US-03, US-04, US-07 i ST-010 US-01, US-02, US-03, US-06, US-08 i US-10, konzola: kraj ulaza pre unosa naziva materijala ili fascikle, veze, izbora datoteka ili izbora stavke (US-03 u ST-010: i prazan red umesto novog naziva fascikle; US-06 i US-08: i prazan red pri izboru odredišta; US-10: svaki odgovor koji nije potvrda uklanjanja) | — (samo konzola) |
| `struktura.neispravna` | ST-010 US-04, fascikla ne može da se poveže sa korenom strukture (nepostojeća nadređena fascikla, ciklus, ponovljen identifikator); US-05, materijal je u nepostojećoj fascikli | 500 |
| `konfiguracija.neispravna` | neispravna podešavanja | greška pri pokretanju |
| `zahtev.otkazan` | `CancellationToken` je otkazan | otvoreno pitanje (trenutno 400) |

U API-ju kod prevodi `MaterialEndpoints.ToHttp`, a u konzoli svaka forma za sebe (npr. `UploadAttachmentsForm.DescribeFailure`).

### Postepeni prelazak i privremeni mostovi

Svaki član tima refaktoriše svoj deo ST-009. Dok deo koda radi sa `MaterialResult`, a deo još sa izuzecima, na spoju postoji **most**: mala izmena koja čuva staro ponašanje koda koji još nije prebačen. Svaki most je u kodu označen komentarom `TODO(ST-009 Result)`.

| # | Gde | Šta radi | Uklanja se kada |
| --- | --- | --- | --- |
| M1 | `AttachFileToMaterialHandler` (poziv `IMaterialAttachmentRepository.AddAsync`) | neuspeh upisa pretvara u isti izuzetak kao ranije (`OperationCanceledException` za `zahtev.otkazan`, inače `InvalidOperationException`), da bi postojeći `catch` obrisao sačuvanu datoteku | ✔ uklonjen (Seciii): neuspeh upisa briše sačuvanu datoteku i vraća se kao `Failure` |
| M2 | `UploadMaterialAttachmentsHandler.SaveOneAsync` | hvata `AttachmentRejectedException`, `OperationCanceledException` i ostale izuzetke iz `AttachFileToMaterialHandler` | ✔ uklonjen (Seciii, na zahtev nikolah712): greška `AttachFileToMaterialHandler`-a se po kodu prevodi u rezultat po datoteci; jedini preostali `catch` (`IOException` i `UnauthorizedAccessException`, isto kao u `LocalDiskAttachmentFileStorage`) je na granici prema ulazu, oko `OpenReadStream` |
| M3 | `RemoveMaterialAttachmentHandler.TryDeleteStoredContentAsync` | hvata izuzetke iz `IAttachmentFileStorage.DeleteAsync` | ✔ uklonjen (Seciii, na zahtev nikolah712): `DeleteAsync` vraća `MaterialResult`; ishod brisanja se namerno ne prosleđuje, jer greška brisanja ne sme da poništi uspešno uklanjanje |
| M4 | `MaterialEndpoints.ExecuteAsync` | prevodi izuzetke u HTTP za endpoint koji još nije prebačen (Create) | ✔ uklonjen (7mariJa): Create koristi `ToHttp`, `ExecuteAsync` je obrisan |
| M5 | `St009Scenario` (dodavanje spoljne veze) | **uklonjen** (US-03, josicivana): `AddMaterialExternalLinkHandler` vraća `MaterialResult`, a scenario proverava `IsSuccess` | — |
| M6 | `CreateMaterialHandler` (poziv `IMaterialRepository.AddAsync`) | neuspeh upisa pretvara u isti izuzetak kao ranije (`OperationCanceledException` za `zahtev.otkazan`, inače `InvalidOperationException`); proverava `is { IsFailure: true }` jer Moq bez `Setup` vraća `null` | ✔ uklonjen (7mariJa): greška repozitorijuma se prosleđuje kao `Failure` |
| M7 | konstruktor `Material` | zadržava tri provere (identifikator, izvođenje, naziv) sa `ArgumentException`, da pravilo ne nestane dok ne postoji u `CreateMaterialHandler` | ✔ uklonjen (7mariJa): provere izvođenja i naziva su u `CreateMaterialHandler`; identifikator pravi handler (`Guid.NewGuid()`) |

Klase izuzetaka `MaterialAccessDeniedException` i `AttachmentRejectedException` uklanjaju njihovi vlasnici tek kada ih više niko ne koristi. ✔ `AttachmentRejectedException` je uklonjen (maartaa131). ✔ `MaterialAccessDeniedException` je uklonjen (7mariJa).

### Odnos prema ADR-0002

ADR-0002 navodi da se odbijanje priloga prijavljuje izuzetkom `AttachmentRejectedException`. Pravila iz ADR-0002 (dozvoljeni tipovi, maksimalna veličina, tekst poruke) ostaju ista. Menja se samo **način prijave**: u već prebačenim delovima odbijanje se vraća kao `Failure` sa kodom `prilog.tip_nije_dozvoljen` ili `prilog.prevelik` i istom porukom. Posle uklanjanja `AttachmentRejectedException` to važi za ceo ST-009. Sam ADR-0002 se ovim ne menja.

## Posledice

- Potpis metode pokazuje da operacija može da ne uspe. Pozivalac ne mora da zna koje izuzetke treba da hvata, a za sve greške postoji jedan kanal (`IsFailure` + `Error.Code`).
- Prevod greške u HTTP ili u tekst za konzolu nalazi se na jednom mestu po pozivaocu (`ToHttp`, `DescribeFailure`).
- Poruke su čist tekst, bez sufiksa ` (Parameter 'x')` koji je `ArgumentException` dodavao.
- **Rizik:** kompajler ne upozorava kada se `MaterialResult` ignoriše (npr. `await repo.AddAsync(x);` bez provere). Svaki poziv metode koja vraća `MaterialResult` mora se proveriti ručno i pokriti testom.
- **Rizik:** provere `is null`, `Is.Null` i `Is.Not.Null` nad metodom koja je prešla sa `T?` na `MaterialResult<T>` i dalje se kompajliraju, ali više ne proveravaju ništa korisno. Pri prelasku treba ih pretražiti i zameniti sa `IsSuccess`/`IsFailure`.
- **Rizik:** kodovi su stringovi, pa greška u kucanju prolazi kompajler. Testovi zato proveravaju tačan kod.
- Domain modeli ne čuvaju svoja pravila. Model se može napraviti u neispravnom stanju ako neko zaobiđe handler, pa sve izmene moraju ići kroz handlere.
- Dok traje prelazak, ST-009 ima mešovit model (deo kroz `MaterialResult`, deo kroz izuzetke), uz dokumentovane mostove M1–M5.

## Povezanost sa specifikacijom

- **Pogođeni zahtevi:** ST-009 (US-04, US-05, US-06, US-07 u prvom delu; ostale US prelaze postepeno). Poslovna pravila se ne menjaju.
- **Promena javnih ugovora i zavisnosti:**
  - novi tipovi `MaterialResult<TValue>`, `MaterialResult`, `MaterialError`, `Unit`;
  - `IMaterialAttachmentRepository`: `AddAsync` vraća `Task<MaterialResult<Unit>>`, `GetByIdAsync` vraća `Task<MaterialResult<MaterialAttachment>>`, `RemoveAsync` vraća `Task<MaterialResult<Unit>>`;
  - `RemoveMaterialAttachmentHandler.HandleAsync` vraća `Task<MaterialResult<Unit>>`; enum `RemoveMaterialAttachmentOutcome` je uklonjen;
  - `UploadMaterialAttachmentsHandler.HandleAsync` vraća `Task<MaterialResult<IReadOnlyList<AttachmentUploadResult>>>`;
  - `MaterialAttachment` više ne proverava podatke i ima prazan konstruktor;
  - (US-02, US-08, anikamilovanovic) `IMaterialRepository`: `AddAsync` i `UpdateAsync` vraćaju `Task<MaterialResult<Unit>>` (kodovi `materijal.duplikat`, `materijal.nije_pronadjen`, `zahtev.otkazan`); `GetByIdAsync` namerno ostaje `Task<Material?>`, jer „nije pronađen” nije izuzetak, a pozivaoci proveravaju `is null`; **Promenjeno u trećem delu (nikolah712):** `GetByIdAsync` i `ListByOfferingAsync` vraćaju `MaterialResult` (videti niže).
  - (US-02) `UpdateMaterialDetailsHandler.HandleAsync` vraća `Task<MaterialResult<Unit>>` umesto `bool`; provere naziva i vremena izmene preseljene su iz `Material.UpdateDetails` u handler;
  - (US-08) `PublishMaterialHandler.HandleAsync` vraća `Task<MaterialResult<Unit>>`; enum `PublishMaterialOutcome` je uklonjen (`materijal.nije_pronadjen`, `materijal.nije_nacrt`); provera stanja preseljena je iz `Material.Publish` u handler;
  - `Material` ima prazan konstruktor; ni konstruktor sa parametrima, ni `UpdateDetails`, ni `Publish` ne proveravaju podatke;
  - (US-01, 7mariJa) `CreateMaterialHandler.HandleAsync` vraća `Task<MaterialResult<Guid>>` (kodovi `zahtev.otkazan`, `materijal.pristup_odbijen`, `materijal.validacija` i greške repozitorijuma); otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup; provere izvođenja i naziva preseljene su iz konstruktora `Material` u handler, uz isti redosled (pristup pre validacije) i iste poruke;
  - (US-01) `InMemoryOfferingStaffChecker` za otkazan zahtev vraća `false` umesto izuzetka (handler otkazivanje proverava pre njega i vraća `zahtev.otkazan`); port `IOfferingStaffChecker` ostaje `Task<bool>` zbog usklađenosti sa ugovorom ST-005;
  - (US-01) `CreateMaterialForm` proverava `IsFailure` umesto dva `catch` bloka; `MaterialEndpoints.ExecuteAsync` je uklonjen;
  - (US-03, josicivana) `IMaterialExternalLinkRepository.AddAsync` vraća `Task<MaterialResult<Unit>>` (kodovi `veza.duplikat`, `zahtev.otkazan`); `ListByMaterialAsync`, `GetByIdAsync` i `RemoveAsync` zadržavaju potpise (vodič 4.2), bez `ThrowIfCancellationRequested`; **Promenjeno u trećem delu (nikolah712):** `GetByIdAsync` vraća `MaterialResult` (videti niže).
  - (US-03) `AddMaterialExternalLinkHandler.HandleAsync` vraća `Task<MaterialResult<Guid>>` umesto `Guid?` (kodovi `materijal.nije_pronadjen`, `materijal.pristup_odbijen`, `veza.validacija`, `zahtev.otkazan`); otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup (isto kao US-01);
  - (US-03) provere spoljne veze preseljene su iz konstruktora `MaterialExternalLink` u novu klasu `MaterialExternalLinkRules` (`ValidateUrl`, `Create`), koju koriste handler i `ExternalLinkField`; `MaterialExternalLink` ima prazan konstruktor i ne proverava podatke, a adresu koja nije zadata (`null`) ili nije apsolutna čuva kao `EmptyUrl` bez izuzetka;
  - (US-03) `ExternalLinkField.Read` vraća `MaterialResult<MaterialExternalLink>` umesto `MaterialExternalLink?` (kodovi `veza.validacija`, `veza.nije_uneta`, `unos.prekinut`); tekst koji polje ispisuje se ne menja;
  - (7mariJa) `MaterialAccessDeniedException` je uklonjen: posle uklanjanja mosta M5 (US-03) više ga niko nije koristio, a odbijen pristup se prijavljuje kodom `materijal.pristup_odbijen`;
  - (US-07, nikolah712, drugi deo) `RemoveMaterialExternalLinkHandler.HandleAsync` vraća `Task<MaterialResult<Unit>>`; enum `RemoveMaterialExternalLinkOutcome` je uklonjen (kodovi `zahtev.otkazan`, `materijal.nije_pronadjen`, `materijal.pristup_odbijen`, `veza.nije_pronadjena`); otkazan zahtev se proverava prvi, jer `IMaterialExternalLinkRepository` ne prijavljuje otkazivanje (isto kao US-03); `RemoveMaterialSourceForm` i DELETE `/materials/{id}/links/{linkId}` (preko `ToHttp`) proveravaju `IsFailure`, uz iste tekstove i HTTP statuse kao ranije;
  - (US-10, josicivana, drugi deo) `ListPublishedMaterialsForStudentHandler.HandleAsync` vraća `Task<MaterialResult<IReadOnlyList<StudentMaterialListItem>>>` (kod neuspeha prazna lista); kodovi `zahtev.otkazan` i `materijal.pristup_odbijen` (korisnik ili izvođenje nisu zadati, ili korisnik nije aktivan student izvođenja, ST-006), bez novih kodova; otkazan zahtev se proverava prvi, pre čitanja članstva i materijala; uklonjene su provere `ThrowIfNull`; `StudentMaterialListView` i GET `/offerings/{id}/materials` (preko `ToHttp`, umesto `ExecuteAsync`) proveravaju `IsFailure`, uz iste tekstove i HTTP statuse kao ranije (401, 403, 200). `IMaterialRepository.ListByOfferingAsync` (koristi ga i `ListMaterialsForStaffHandler`, anikamilovanovic) namerno nije menjan: za otkazan zahtev i dalje baca izuzetak, a oblik prelaska usaglašavaju autori oba handlera;
  - (US-08, anikamilovanovic, drugi deo) `ListMaterialsForStaffHandler.HandleAsync` vraća `Task<MaterialResult<IReadOnlyList<StaffMaterialListItem>>>` (kod neuspeha prazna lista); kodovi `zahtev.otkazan` i `materijal.pristup_odbijen` (korisnik ili izvođenje nisu zadati, ili korisnik nije nastavno osoblje izvođenja), bez novih kodova i uz istu poruku; otkazan zahtev se proverava prvi, isto kao US-10; po dogovoru autora US-08 i US-10, `IMaterialRepository.ListByOfferingAsync` zadržava potpis i ne prijavljuje otkazivanje (isto kao `ListByMaterialAsync`), pa otkazivanje proverava handler; uklonjene su provere `ThrowIfNull` u handleru i u `StaffMaterialListForm`. `StaffMaterialListForm` umesto `catch` i enuma `PublishMaterialOutcome` proverava `IsFailure` i `Error.Code` liste i objave; tekstovi ostaju isti, osim odbijanja zbog datoteka: forma ispisuje poruku handlera (`materijal.nedostaju_datoteke`, sa nazivima priloga) i dodaje „Materijal ostaje nacrt/povučen.” (dogovoreno sa nikolah712); u tabelu kodova dodat je `materijal.nedostaju_datoteke`, a opis `materijal.nije_nacrt` usklađen je sa ponovnom objavom povučenog materijala (US-09);
  - (US-06, Seciii) `IAttachmentFileStorage`: `SaveAsync` vraća `Task<MaterialResult<string>>` (ključ; kod neuspeha prazan string), a `DeleteAsync` vraća `Task<MaterialResult<bool>>` (`true` obrisano, `false` nije bilo šta da se obriše); kodovi `prilog.cuvanje_neuspesno` i `zahtev.otkazan`. `OpenReadAsync` namerno ostaje `Task<Stream?>`, jer ga koriste delovi drugih US koji još nisu na `main`;
  - (US-06) `LocalDiskAttachmentFileStorage` je granica infrastrukture: `IOException`, `UnauthorizedAccessException` i `OperationCanceledException` iz diska i .NET-a hvataju se u `SaveAsync`/`DeleteAsync` i pretvaraju u `Failure`; poruka ne sadrži tekst izuzetka ni putanju;
  - (US-06) `AttachFileToMaterialHandler.HandleAsync` vraća `Task<MaterialResult<Guid>>` umesto `Guid?` (kodovi `prilog.validacija`, `prilog.tip_nije_dozvoljen`, `prilog.prevelik`, `materijal.nije_pronadjen`, `zahtev.otkazan` i greške skladišta i repozitorijuma priloga); poruke odbijanja i dalje daje `AttachmentUploadPolicy.DescribeRejection`;
  - (US-06) prevelika datoteka bez poznate dužine: brojač bajtova više ne prekida čitanje izuzetkom, već prestaje da predaje sadržaj; handler briše skraćeni sačuvani sadržaj i vraća `prilog.prevelik`, pa ni tada ne ostaju ni zapis ni datoteka;
  - (US-06) `UploadMaterialAttachmentsHandler.SaveOneAsync` je prilagođen novom povratnom tipu (kod greške → rezultat po datoteci, isto ponašanje kao ranije), a mostovi M2 i M3 su uklonjeni; `AttachmentRejectedException` u `src` više niko ne koristi (posle uklanjanja M4), pa ga vlasnik (US-05) može obrisati;
  - (US-05, maartaa131) `AttachmentUploadPolicy.Create(allowedExtensions, maxSizeInBytes)` proverava konfiguraciju i vraća `MaterialResult<AttachmentUploadPolicy>` (kod `konfiguracija.neispravna`, iste poruke kao ranije); `null` lista ekstenzija tretira se kao prazna; kod neuspeha vrednost je polisa bez dozvoljenih tipova, pa nijedna datoteka ne prolazi;
  - (US-05) konstruktor `AttachmentUploadPolicy` je privatan i ne proverava vrednosti (ekstenzije samo svodi na mala slova i spaja duplikate); polisa se pravi isključivo kroz `Create`, pa neispravna polisa (npr. ekstenzija `pdf` bez tačke) ne može da nastane. Pozivaoci (`St009Scenario`, `UploadMaterialAttachmentsHandlerTests`, `UploadMaterialAttachmentsResultTests`, `UploadAttachmentsFormTests`, `AttachFileToMaterialHandlerTests`) umesto `new AttachmentUploadPolicy(...)` koriste `AttachmentUploadPolicy.Create(...).Value`; vrednosti su ispravne, pa se ponašanje ne menja;
  - (US-05) `AttachmentUploadPolicy.DescribeRejection` za nepoznat razlog vraća opštu poruku „Datoteka '<naziv>' nije priložena.” umesto izuzetka;
  - (US-05) `AttachmentRejectedException` je obrisan; enum `AttachmentRejectionReason` je bez izmena premešten u svoj fajl (`AttachmentRejectionReason.cs`, isti namespace);
  - (US-05) `UploadAttachmentsForm.CheckAgainstPolicy` (privatna provera na klijentu) vraća `MaterialResult` umesto `string?` sa `null` za ispravnu datoteku (kodovi `prilog.tip_nije_dozvoljen` i `prilog.prevelik`, iste poruke kao na serveru); ispis forme se ne menja;
  - (US-11, US-12, 7mariJa, drugi deo) `DownloadMaterialAttachmentHandler.HandleAsync` vraća `Task<MaterialResult<DownloadedAttachment>>` (kod neuspeha prazan prilog i `Stream.Null`); enum `DownloadMaterialAttachmentOutcome` i record `DownloadMaterialAttachmentResult` su uklonjeni; kodovi `zahtev.otkazan`, `materijal.nije_pronadjen`, `materijal.pristup_odbijen`, `prilog.nije_pronadjen` i novi `prilog.sadrzaj_nedostaje`; otkazan zahtev se proverava prvi; uklonjene su provere `ThrowIfNull` u handleru i u `AttachmentDownloadView`; `AttachmentDownloadView.DownloadAsync` vraća `Task<MaterialResult<string>>` umesto putanje ili `null`; prikaz i GET `/materials/{id}/attachments/{attachmentId}` (preko `ToHttp`, umesto `ExecuteAsync`) proveravaju `IsFailure`, uz iste tekstove i HTTP statuse kao ranije. `IAttachmentFileStorage.OpenReadAsync` namerno nije menjan;
  - (US-11, maartaa131, drugi deo) `GetMaterialDetailsHandler.HandleAsync` vraća `Task<MaterialResult<MaterialDetails>>` (kod neuspeha prazni detalji); `GetMaterialDetailsOutcome` i `GetMaterialDetailsResult` su uklonjeni; kodovi `zahtev.otkazan`, `materijal.nije_pronadjen` (materijal ne postoji ili nije objavljen, uz istu poruku) i `materijal.pristup_odbijen`, bez novih kodova; otkazan zahtev se proverava prvi; uklonjene su provere `ThrowIfNull`; `GetMaterialDetailsQuery`, `MaterialDetails`, `MaterialDetailsLink` i `MaterialDetailsAttachment` su klase umesto `record` tipova; `MaterialDetailsView.ShowAsync` vraća `Task<MaterialResult<MaterialDetails>>` umesto detalja ili `null`, uz iste tekstove kao ranije;
  - (US-11, maartaa131, drugi deo) `AttachmentFileSaver.SaveAsync` vraća `Task<MaterialResult<string>>` (putanja; kod neuspeha prazan string) sa kodovima `zahtev.otkazan`, `konfiguracija.neispravna` (direktorijum nije zadat; ranije `ArgumentException` iz konstruktora) i `prilog.cuvanje_neuspesno`; klasa je granica prema disku, pa se `IOException`, `UnauthorizedAccessException` i `OperationCanceledException` hvataju u njoj, a poruka ne sadrži tekst izuzetka ni putanju; `AttachmentDownloadView` grešku čuvanja ispisuje kao „Preuzimanje nije uspelo: …” (ranije je izuzetak prolazio dalje); `FileSizeFormatter.Format` za negativnu veličinu vraća „nepoznata veličina” umesto izuzetka;
  - (US-09, Seciii, drugi deo) `WithdrawMaterialHandler.HandleAsync` vraća `Task<MaterialResult<Unit>>`; enum `WithdrawMaterialOutcome` je uklonjen; kodovi `zahtev.otkazan`, `materijal.nije_pronadjen`, `materijal.pristup_odbijen` i novi `materijal.nije_objavljen` (ista poruka kao ranije: „Povući se može samo objavljen materijal.”), uz greške repozitorijuma iz `UpdateAsync`, koje se više ne ignorišu; otkazan zahtev se proverava prvi, jer `IOfferingStaffChecker` za otkazan zahtev vraća `false`, pa bi se inače prijavio kao odbijen pristup (isto kao US-01, US-03, US-07); redosled ostalih provera je isti (materijal → pravo → stanje); uklonjene su provere `ThrowIfNull` u handleru i u `WithdrawMaterialForm`;
  - (US-09) provera stanja preseljena je iz `Material.Withdraw` u handler: `Withdraw` više ne baca `InvalidOperationException`, već samo menja stanje (isto kao `Publish`, US-08);
  - (US-09) `WithdrawMaterialForm` umesto `catch` i enuma proverava `IsSuccess` i `Error.Code`; ispisani tekstovi i povratna vrednost `RunAsync` su isti kao ranije, a `St009Scenario` nije menjan;
  - (nikolah712, treći deo) novi `GetMaterialForStaffHandler` vraća `Task<MaterialResult<StaffMaterialDetails>>` (kod neuspeha prazni podaci): naziv, opis, stanje, vreme izmene, veze i priloge materijala za nastavno osoblje. Kodovi `zahtev.otkazan`, `materijal.nije_pronadjen` i `materijal.pristup_odbijen`, bez novih kodova. Po uzoru na referentni projekat, konzolne forme treba da ga koriste umesto direktnog čitanja repozitorijuma, koje je prikazivalo podatke pre provere prava; forme prelaze na njega u narednom koraku;
  - (US-04, US-07, nikolah712, treći deo) `UploadAttachmentsForm` i `RemoveMaterialSourceForm` podatke čitaju kroz `GetMaterialForStaffHandler`, a ne kroz repozitorijume. `RemoveMaterialSourceForm` zato korisniku koji nije nastavno osoblje više ne prikazuje naziv materijala, priloge i veze, nego odmah ispisuje odbijanje („Ništa nije uklonjeno: Podatke materijala vidi samo nastavno osoblje izvođenja.”); ostali tekstovi su isti. Ako lista posle uspešnog slanja ili uklanjanja ne može da se pročita, ishod ostaje uspešan, a greška čitanja se ispisuje;
  - (US-01, 7mariJa, treći deo) `CreateMaterialForm.RunAsync` vraća `Task<MaterialResult<Guid>>` umesto `Guid?` sa `null`; kraj ulaza pre naziva daje `unos.prekinut`, a greška `CreateMaterialHandler`-a se prosleđuje; ispis forme se ne menja;
  - (US-07, nikolah712, treći deo) `RemoveMaterialSourceForm.ReadSelection` (privatna) vraća `MaterialResult<Source>` umesto `Source?` sa `null`; kodovi `izbor.nije_unet` (novi, samo konzola) i `unos.prekinut`; ispis forme se ne menja;
  - (US-04, US-05, maartaa131, treći deo) `UploadAttachmentsForm.RunAsync` vraća `Task<MaterialResult<IReadOnlyList<AttachmentUploadResult>>>` umesto liste ili `null` (kod neuspeha prazna lista); kodovi `unos.prekinut` (kraj ulaza pre praznog reda), `prilog.validacija` (nije izabrana nijedna datoteka ili su sve izabrane nestale) i greške `UploadMaterialAttachmentsHandler`-a, koje se prosleđuju nepromenjene; tekstovi u konzoli su isti. Veličina datoteke se čita na jednom mestu (privatni `ReadLength`), koji je granica prema disku: `IOException` i `UnauthorizedAccessException` iz `FileInfo.Length` hvataju se i vraćaju kao `prilog.validacija`, pa forma ne puca kada datoteka nestane između izbora i slanja. Nestala datoteka se izostavlja uz poruku, a ostale izabrane se šalju, kao i datoteka odbijena pri unosu (US-05). Privatni `FormatSize` je uklonjen; lista priloga koristi `FileSizeFormatter.Format`, uz isti ispis;
  - (US-02, anikamilovanovic, treći deo) `EditMaterialDetailsForm` podatke čita kroz `GetMaterialForStaffHandler`, a ne kroz `IMaterialRepository`, i pre izmene i posle čuvanja (bez `saved!`). Korisniku koji nije nastavno osoblje zato više ne prikazuje naziv i opis, nego odmah ispisuje odbijanje („Izmena nije sačuvana: Podatke materijala vidi samo nastavno osoblje izvođenja.”); ostali tekstovi su isti. Pravo izmene i dalje proverava `UpdateMaterialDetailsHandler`. Ako podaci posle čuvanja ne mogu da se pročitaju, ishod ostaje uspešan, a greška čitanja se ispisuje;
  - (US-09, Seciii, treći deo) `WithdrawMaterialForm` podatke čita kroz `GetMaterialForStaffHandler`, a ne kroz `IMaterialRepository`. Korisniku koji nije nastavno osoblje zato više ne prikazuje naziv i stanje i ne traži potvrdu, nego odmah ispisuje odbijanje („Materijal nije povučen: Podatke materijala vidi samo nastavno osoblje izvođenja.”); ostali tekstovi su isti. Pravo povlačenja i dalje proverava `WithdrawMaterialHandler`;
  - (US-10, josicivana, treći deo) `StudentMaterialListView.ShowAsync` vraća `Task<MaterialResult<IReadOnlyList<StudentMaterialListItem>>>` umesto liste ili `null`; grešku handlera prosleđuje (`zahtev.otkazan`, `materijal.pristup_odbijen`), bez novih kodova, a prazna lista je uspeh; ispis se ne menja;
  - (US-04, US-05, nikolah712, treći deo) `src/Api/Program.cs`, samo blok ST-009: neispravna `AttachmentUploadPolicy` i nezadat `MaterialAttachments:StorageRootPath` više ne bacaju `InvalidOperationException`, nego ispisuju istu poruku na standardni izlaz za greške, postavljaju `Environment.ExitCode = 1` i zaustavljaju pokretanje sa `return` (isti obrazac kao ST-007, US-7.6). Aplikacija se i dalje ne pokreće sa neispravnom konfiguracijom;
  - (US-06, US-08, US-11, US-12, Seciii, treći deo) `IAttachmentFileStorage.OpenReadAsync` vraća `Task<MaterialResult<Stream>>` umesto `Stream?` sa `null` (kod neuspeha `Stream.Null`). Kodovi: `prilog.sadrzaj_nedostaje` (nema datoteke ili ključ nije u formatu skladišta), `zahtev.otkazan` (više se ne baca `OperationCanceledException`) i novi `prilog.citanje_neuspesno` (`IOException` i `UnauthorizedAccessException` pri otvaranju; poruka ne sadrži putanju). Konstruktor `LocalDiskAttachmentFileStorage` više ne baca `ArgumentException` i ne dira disk: `Directory.CreateDirectory` je premešten u `SaveAsync`, unutar `try`, a nezadat korenski direktorijum operacije prijavljuju kao `prilog.cuvanje_neuspesno` (čuvanje i brisanje) ili `prilog.citanje_neuspesno` (čitanje); ispravnost podešavanja proverava `Program.cs` pri pokretanju. `DownloadMaterialAttachmentHandler` grešku skladišta prosleđuje. `PublishMaterialHandler` kao datoteku koja nedostaje računa samo `prilog.sadrzaj_nedostaje`, a ostale greške skladišta zaustavljaju objavu i prosleđuju se;
  - (US-02, US-03, US-07–US-12, nikolah712, treći deo) `IMaterialRepository.GetByIdAsync` vraća `Task<MaterialResult<Material>>` umesto `Material?` (kodovi `materijal.nije_pronadjen` sa porukom „Materijal ne postoji.” i `zahtev.otkazan`; kod neuspeha prazan materijal), a `ListByOfferingAsync` vraća `Task<MaterialResult<IReadOnlyList<Material>>>` (kod `zahtev.otkazan` umesto `OperationCanceledException`; kod neuspeha prazna lista). `IMaterialExternalLinkRepository.GetByIdAsync` vraća `Task<MaterialResult<MaterialExternalLink>>` (kodovi `veza.nije_pronadjena` i `zahtev.otkazan`; kod neuspeha prazna veza); `RemoveAsync` zadržava `bool`. Svih 11 handlera koji čitaju materijal za `materijal.nije_pronadjen` vraćaju svoju dosadašnju poruku, a ostale greške repozitorijuma prosleđuju nepromenjene; isto važi za vezu u `RemoveMaterialExternalLinkHandler`. Liste materijala prosleđuju grešku repozitorijuma. `ListPublishedMaterialsForStudentHandler` više ne preskače `null` stavke, jer ih ugovor ne dozvoljava. Novih kodova nema; tekstovi poruka i HTTP ponašanje su isti;
  - (US-02, US-08, US-09, ST-010 US-06, nikolah712) `Material` ima broj verzije (`Version`), a `IMaterialRepository.UpdateAsync` čuva samo izmenu poslednje sačuvane verzije i povećava broj; zastarelu kopiju odbija novim kodom `materijal.zastarela_verzija`. Handleri kod prosleđuju nepromenjen, a `ToHttp` ga prevodi u 409. Ranije je poslednje čuvanje pregazilo prethodno, pa je npr. premeštanje moglo da vrati povučen materijal u objavljen;
  - (ST-010 US-05, US-06, US-10, nikolah712) `IMaterialRepository` dobija `MoveAsync` (premeštanje sa proverom odredišta), a `AddAsync` i `UpdateAsync` odbijaju materijal čija fascikla ne postoji na njegovom izvođenju (`fascikla.nije_pronadjena`). `IMaterialFolderRepository.RemoveAsync` odbija i fasciklu sa materijalima (`fascikla.nije_prazna`). Provere su nedeljive sa izmenom, jer oba memorijska repozitorijuma dele `InMemoryMaterialStore`. `RemoveMaterialFolderHandler` više ne zavisi od `IMaterialRepository`, a `MoveMaterialToFolderHandler` od `IMaterialFolderRepository`. Novih kodova nema; tekstovi poruka i HTTP ponašanje su isti;
  - (US-06, nikolah712) `AttachmentUploadResult.Attachment` više nije `null` za nesačuvanu datoteku, nego prazan `UploadedAttachment` (isto pravilo kao fallback u `MaterialResult`). U JSON odgovoru je zato `attachment` uvek objekat, a ishod se čita iz `saved`;
  - HTTP ponašanje endpointa se ne menja (isti statusi, isti ključevi i tekstovi poruka), osim novog koda `prilog.citanje_neuspesno`, koji preuzimanje priloga vraća kao 500 (ranije je takva greška diska bila neuhvaćen izuzetak), i dve izmene iznad (409 pri premeštanju materijala i prazan `attachment`).
- **Uticaj na čuvanje i migraciju podataka:** nema.
- **Testovi koji proveravaju odluku:**
  - `tests/Tests/Application/MaterialResultTests.cs`
  - `tests/Tests/Infrastructure/InMemoryMaterialRepositoryTests.cs`, `InMemoryMaterialRepositoryListByOfferingTests.cs` i `InMemoryMaterialExternalLinkRepositoryTests.cs` (treći deo: provere `null` i izuzetka pri otkazivanju zamenjene proverom koda; dodati testovi otkazivanja), a u testovima handlera i formi provere `Is.Null`/`Is.Not.Null` nad repozitorijumom zamenjene proverom `IsSuccess` ili koda greške; dodati testovi prosleđivanja greške repozitorijuma (`PublishMaterialHandlerTests`, `ListMaterialsForStaffHandlerTests`, `RemoveMaterialExternalLinkHandlerTests`)
  - `tests/Tests/Api/MaterialAttachmentsStartupConfigTests.cs` (neispravna podešavanja priloga zaustavljaju pokretanje bez izuzetka)
  - `tests/Tests/Domain/MaterialAttachmentTests.cs`
  - `tests/Tests/Infrastructure/InMemoryMaterialAttachmentRepositoryTests.cs`
  - `tests/Tests/Application/RemoveMaterialAttachmentHandlerTests.cs`
  - `tests/Tests/Application/UploadMaterialAttachmentsHandlerTests.cs`
  - `tests/Tests/Application/UploadMaterialAttachmentsResultTests.cs`
  - `tests/Tests/Application/MaterialExternalLinkRulesTests.cs`, `tests/Tests/Application/AddMaterialExternalLinkHandlerTests.cs`, `tests/Tests/Infrastructure/InMemoryMaterialExternalLinkRepositoryTests.cs`, `tests/Tests/Domain/MaterialExternalLinkTests.cs`, `tests/Tests/ConsoleUi/ExternalLinkFieldTests.cs`, `tests/Tests/ConsoleUi/ExternalLinkListViewTests.cs` (US-03)
  - `tests/Tests/Application/AttachFileToMaterialHandlerTests.cs` (provere izuzetaka zamenjene proverom koda; dodati testovi otkazivanja)
  - `tests/Tests/Infrastructure/LocalDiskAttachmentFileStorageTests.cs` i `LocalDiskAttachmentFileStorageDeleteTests.cs` (granica infrastrukture: greška diska, otkazivanje pre i tokom čuvanja, poruka bez putanje; u trećem delu: `OpenReadAsync` vraća kodove umesto `null` i izuzetaka, zaključana datoteka daje `prilog.citanje_neuspesno`, nezadat korenski direktorijum ne obara konstruktor, a direktorijum se pravi tek pri čuvanju; test `Constructor_WithoutRootPath_Throws` je obrisan), `tests/Tests/Application/DownloadMaterialAttachmentHandlerTests.cs` i `tests/Tests/Application/PublishMaterialHandlerTests.cs` (greška čitanja iz skladišta se prosleđuje; objava je ne računa kao datoteku koja nedostaje)
  - `tests/Tests/Infrastructure/InMemoryMaterialRepositoryTests.cs` (i zastarela verzija i istovremeno čuvanje)
  - `tests/Tests/Application/ConcurrentMaterialChangeTests.cs` (tuđa izmena između učitavanja i čuvanja, za sva četiri handlera) i `tests/Tests/Api/MoveMaterialToFolderApiTests.cs` (409)
  - `tests/Tests/Application/UpdateMaterialDetailsHandlerTests.cs`
  - `tests/Tests/Application/PublishMaterialHandlerTests.cs`
  - `tests/Tests/Domain/MaterialTests.cs`
  - `tests/Tests/ConsoleUi/EditMaterialDetailsFormTests.cs` (u prvom delu prolazi bez izmena; u trećem delu dopunjen: korisnik bez prava ne vidi naziv i opis)
  - `tests/Tests/Application/WithdrawMaterialHandlerTests.cs` (US-09; provere enuma i izuzetaka zamenjene proverom koda i poruke; dodati testovi otkazivanja i greške repozitorijuma), `tests/Tests/Domain/MaterialWithdrawTests.cs` (uklonjeni testovi izuzetaka iz modela; ista pravila pokriva handler), `tests/Tests/Application/WithdrawnMaterialRepublishTests.cs` (prilagođen `MaterialResult` ugovorima US-06, US-02 i US-08) i `tests/Tests/ConsoleUi/WithdrawMaterialFormTests.cs` (u drugom delu prolazi bez izmena, osim obrisanog testa `ThrowIfNull` čuvara; u trećem delu dopunjen: korisnik bez prava ne vidi naziv i stanje)
  - `tests/Tests/Application/CreateMaterialHandlerTests.cs` (provere izuzetaka zamenjene proverom koda; preuzeti testovi praznog naziva i izvođenja iz `MaterialTests`)
  - `tests/Tests/ConsoleUi/CreateMaterialFormTests.cs` (provere `null` zamenjene proverom koda; provere ispisa bez izmena)
  - `tests/Tests/Api/MaterialEndpointsApiTests.cs` i `tests/Tests/ConsoleUi/UploadAttachmentsFormTests.cs` (prolaze bez izmena, što potvrđuje da je ponašanje spolja isto)
  - `tests/Tests/ConsoleUi/UploadAttachmentsFormTests.cs` (US-04, treći deo: provere `Is.Null` zamenjene proverom koda; dodati testovi datoteke koja nestane pre slanja)
  - `tests/Tests/Application/AttachmentUploadPolicyTests.cs` (provere izuzetaka zamenjene proverom koda i poruke iz `Create`; dodati testovi fallback-a i opšte poruke `DescribeRejection`; testovi konstruktora uklonjeni jer je konstruktor privatan, a isto ponašanje pokrivaju testovi `Create`)
  - `tests/Tests/Application/GetMaterialForStaffHandlerTests.cs` (podaci materijala za nastavno osoblje; korisnik bez prava ne dobija nijedan podatak)
  - `tests/Tests/Application/GetMaterialDetailsHandlerTests.cs`, `tests/Tests/ConsoleUi/MaterialDetailsViewTests.cs`, `tests/Tests/ConsoleUi/AttachmentFileSaverTests.cs`, `tests/Tests/ConsoleUi/AttachmentDownloadViewTests.cs` i `tests/Tests/ConsoleUi/FileSizeFormatterTests.cs` (US-11; provere izuzetaka i `null` zamenjene proverom koda, dodati testovi otkazivanja i greške čuvanja)

## Razmotrene alternative

- **`MaterialResult` u Domain sloju** (`src/Domain/Materials/Results/`): Domain modeli bi mogli da zadrže validaciju i vrate `MaterialResult` preko `Create(...)`. Odbijeno, jer tim prati referentni projekat i ostale timove, kod kojih su result tipovi u Application sloju.
- **Zajednički `Result<TValue>` za ceo projekat:** odbijeno, jer bi to bio zajednički ugovor svih timova, koji zahteva njihovu saglasnost.
- **Posebna result klasa po slučaju upotrebe** (kao `PublishAssignmentResult`, `SubmitWorkResult`): odbijeno, jer bi svaki handler imao drugačiji oblik rezultata, što je suprotno uputstvu za jedinstven `Result<TValue>`.
- **`Value` kao `null` umesto fallback-a:** odbijeno, jer bi svaki pozivalac morao da proverava `null`, a propuštena provera bi dovela do `NullReferenceException`.
- **Zadržavanje `ThrowIfNull` čuvara kao dozvoljenog izuzetka:** razmatrano, jer `null` zavisnost predstavlja grešku programera, a ne poslovnu grešku. Odbijeno da bi kod pratio referentni projekat. Može se ponovo otvoriti uz odobrenje asistenta.

## Otvorena pitanja

- HTTP status za `zahtev.otkazan` (499 ili 400) i za `materijal.nije_nacrt` i `materijal.nedostaju_datoteke` (400 ili 409; objava još nema endpoint).
- `ByteCountingStream` u `AttachFileToMaterialHandler` nasleđuje .NET `Stream`, čiji ugovor zahteva `NotSupportedException` za `Seek`/`Write`. Da li je to dozvoljen izuzetak od pravila? Za sada je zadržan i dokumentovan u kodu: te metode se nikad ne pozivaju, a prekoračenje veličine više se ne prijavljuje izuzetkom.
- ~~`LocalDiskAttachmentFileStorage`: konstruktor i dalje baca `ArgumentException` za prazan korenski direktorijum (isto pitanje kao konfiguracija pri pokretanju), a `OpenReadAsync` i dalje može da baci za otkazan zahtev ili grešku diska. Prelazak `OpenReadAsync` na `MaterialResult` treba usaglasiti sa autorima objave (US-08) i preuzimanja priloga (US-11, US-12), koji ga koriste.~~ Rešeno (Seciii, treći deo): konstruktor ne baca izuzetak, a `OpenReadAsync` vraća `MaterialResult<Stream>` sa kodovima `prilog.sadrzaj_nedostaje`, `zahtev.otkazan` i `prilog.citanje_neuspesno` (HTTP 500), uz izmene u objavi (US-08) i preuzimanju (US-11, US-12) koje je tim dogovorio.
- ~~Neispravna konfiguracija pri pokretanju (`AttachmentUploadPolicy`, `MaterialAttachments:StorageRootPath` u zajedničkom `src/Api/Program.cs`): kako zaustaviti aplikaciju bez izuzetka, a da se ne promeni ponašanje drugih timova.~~ Rešeno (nikolah712, treći deo): po uzoru na registar podržanih funkcija (ST-007, US-7.6) u istom fajlu, `Program.cs` ispisuje grešku na standardni izlaz za greške, postavlja `Environment.ExitCode = 1` i završava sa `return`. Menja se samo blok ST-009; ponašanje drugih timova je isto.
