# ST-009 + ST-010 — poslovni scenario

- **ST-009 Nastavni materijali:** nastavno osoblje uređuje materijal (naziv, opis, prilozi, spoljne veze) i objavljuje ga ili povlači. Student pregleda opis i preuzima dostupne priloge.
- **ST-010 Organizacija nastavnih materijala:** nastavnik formira tematske celine i fascikle, menja redosled i premešta materijale. Student koristi istu strukturu, sa sadržajem koji mu je dostupan.
- **Dijagrami:** [arhitektura](dijagram-arhitekture.png) · [DFD nivo 1](dfd.png)

## Poslovni scenario

Izvođenje predmeta ERS 2026/27. Svi akteri su sintetički.

| # | Korak | Zahtev | Stanje |
| --- | --- | --- | --- |
| 1 | Nastavnik kreira materijal „Vežbe 1” sa opisom. Materijal se čuva kao **nacrt**; studenti ga ne vide. Prazan naziv se odbija. | ST-009 | urađeno |
| 2 | Nastavnik menja naziv i opis materijala; beleži se vreme poslednje izmene. | ST-009 | urađeno |
| 3 | Nastavnik dodaje spoljnu vezu (puna adresa) ka video snimku. | ST-009 | urađeno (provera adrese i čuvanje, ulaz kroz ConsoleUi); HTTP endpoint planiran |
| 4 | Nastavnik prilaže dve datoteke (PDF i ZIP). Datoteka nedozvoljenog tipa ili prevelika datoteka se odbija sa jasnom porukom. | ST-009 | urađeno |
| 5 | Slanje druge datoteke ne uspe. Sistem **ne prijavljuje** da su obe sačuvane i ne ostavlja zapis priloga bez datoteke. | ST-009 | urađeno |
| 6 | Korisnik koji nije osoblje tog izvođenja pokuša da kreira, izmeni, objavi ili povuče materijal, otpremi ili ukloni prilog, doda ili ukloni spoljnu vezu i biva odbijen. | ST-009, ST-005 | urađeno za sve navedene operacije; API čita stvarna angažovanja (`EngagementOfferingStaffChecker`); čeka integraciju ST-002 |
| 6a | Nastavnik uklanja prilog ili spoljnu vezu materijala. Prilog ili veza drugog materijala se ne može ukloniti preko ovog materijala. | ST-009 | urađeno (ConsoleUi i HTTP `DELETE`) |
| 6b | Upisan student, osoblje drugog izvođenja ili uklonjen saradnik pokuša direktnim pozivom da kreira, preimenuje, pomeri ili ukloni fasciklu ili premesti materijal. Dobija razlog odbijanja, a struktura ostaje ista. | ST-010, ST-005 | urađeno (403, US-07; API testovi `MaterialStructureDeniedChangeApiTests` i `MaterialFolderStaffAccessApiTests`) |
| 7 | Nastavnik pravi fasciklu „Vežbe”, u njoj fasciklu „Vežba 1” i u nju premešta materijal. Identifikator materijala se ne menja. | ST-010 | delimično: kreiranje fascikle u korenu izvođenja (HTTP `POST` i forma u ConsoleUi), kreiranje podfascikle (HTTP `POST` i opcija u prikazu strukture u ConsoleUi, US-02), preimenovanje fascikle (HTTP `PUT` i forma u ConsoleUi, US-03), izbor fascikle pri kreiranju materijala, uz odbijanje fascikle drugog izvođenja (HTTP `POST` i forma u ConsoleUi, US-05), premeštanje materijala u drugu fasciklu ili u koren, uz odbijanje fascikle drugog izvođenja (HTTP `PUT` i akcija „Premesti u…” u ConsoleUi, US-06), promena redosleda fascikli na istom nivou (HTTP `POST` i opcije „g” i „d” u prikazu strukture u ConsoleUi, US-09), uklanjanje prazne fascikle, uz odbijanje neprazne (HTTP `DELETE` i opcija sa potvrdom u prikazu strukture u ConsoleUi, US-10), prikaz strukture za nastavnika (HTTP `GET` i ConsoleUi) i putanja do trenutne fascikle, sa povratkom izborom dela putanje (ConsoleUi, US-12) |
| 8 | Nastavnik pokuša da premesti „Vežbe” u „Vežba 1”. Sistem odbija, jer fascikla ne može postati sopstveni potomak. | ST-010 | urađeno (HTTP `PUT`, odgovor 409 sa razlogom, i opcija „p” u prikazu strukture u ConsoleUi, US-08) |
| 9 | Nastavnik objavljuje materijal. Student tog izvođenja ga vidi u istoj strukturi fascikli i preuzima priloge. | ST-009, ST-010 | ST-009 deo urađen: objava nacrta ili povučenog materijala iz liste za nastavnika (ConsoleUi; objava se odbija ako prilogu nedostaje datoteka), lista objavljenih materijala za studenta (HTTP `GET` i ConsoleUi), detalji materijala (aplikacioni sloj i `MaterialDetailsView`, bez HTTP endpointa) i preuzimanje priloga (HTTP `GET`). ST-010 deo delimično: struktura fascikli za upisanog studenta, samo sa objavljenim materijalima (HTTP `GET` i ConsoleUi, sa otvaranjem materijala) i putanja do trenutne fascikle, samo sa njemu dostupnim nivoima (ConsoleUi, US-12) |
| 10 | Student drugog izvođenja otvori direktnu adresu priloga i biva odbijen. | ST-009, ST-006 | urađeno (403; provera članstva pri svakom preuzimanju) |
| 11 | Nastavnik povlači materijal; studenti ga više ne vide, ni direktnom adresom. | ST-009 | urađeno (povlačenje uz potvrdu kroz ConsoleUi, bez HTTP endpointa; povučen materijal se može ponovo objaviti, a za studenta je isti kao nepostojeći u listi, detaljima i preuzimanju) |

Koraci 1–6, 6a, 7 (kreiranje fascikle i podfascikle, preimenovanje fascikle u korenu, izbor fascikle pri kreiranju materijala, premeštanje materijala, promena redosleda fascikli, uklanjanje prazne fascikle, prikaz strukture i putanja kroz fascikle), 8, 9 (ST-009 deo) i 11 mogu se pokazati kroz `dotnet run --project src/ConsoleUi -- st-009-010` (`St009St010Scenario`). HTTP endpointi u `src/Api` pokrivaju kreiranje materijala, listu za studenta, otpremanje, uklanjanje i preuzimanje priloga i uklanjanje spoljne veze; koraci 6b i 10 se proveravaju kroz API testove (korak 10: `MaterialOtherOfferingAccessApiTests`, `MaterialAttachmentDownloadApiTests`). Članstvo studenta u API-ju proverava `IMembershipReader` iz ST-018 (`EnrollmentMembershipReader`, upisi iz ST-006). Sve je pokriveno i testovima (`dotnet test`). Greške se vraćaju kao `MaterialResult`, bez izuzetaka (ADR-0005).

## Poslovna pravila

**ST-009**
- Materijal pripada konkretnom **izvođenju** predmeta, ne kataloškom predmetu.
- Naziv je obavezan; opis nije. Novi materijal je nacrt.
- Nacrt i povučen materijal nisu dostupni studentima, ni preko identifikatora.
- Za prilog se čuvaju izvorni naziv, tip i veličina. Spoljne veze su pune adrese.
- Prilog nasleđuje pravo pristupa materijala.
- Neispravan prenos ne ostavlja objavljen materijal sa nedostajućom datotekom.
- Podržani tipovi i maksimalna veličina priloga su dokumentovani (ADR-0002, `appsettings.json`).

**ST-010**
- Fascikla ima naziv, opcionu nadređenu fasciklu, redosled i pripadajuće materijale.
- Redosled se određuje unutar istog nivoa strukture.
- Naziv fascikle je obavezan. Nova fascikla se postavlja na kraj svog nivoa.
- Nadređena fascikla mora pripadati istom izvođenju kao i nova fascikla.
- Dve fascikle na istom nivou ne mogu imati isti naziv (bez razlike velikih i malih slova). *Ovo specifikacija ne navodi; dogovor tima.*
- Fascikla ne može postati sopstveni potomak.
- Uklanjanje neprazne fascikle zahteva prethodno premeštanje sadržaja.
- Premeštanje ne menja identifikator materijala.
- Celu strukturu izvođenja, sa stanjem svakog materijala, vidi samo nastavno osoblje tog izvođenja. Prazna struktura nije greška.

**Zajedničko**
- Uređivanje sme samo nastavno osoblje tog izvođenja; pregled samo član tog izvođenja.
- Pravo se proverava nad konkretnim zapisom; skrivanje u UI nije bezbednosna kontrola.
- Odbijena operacija ne menja prethodno važeće stanje.
- Istovremene izmene istog materijala ne poništavaju jedna drugu: čuva se prva, a zahtev koji je materijal učitao pre nje se odbija i ponavlja nad novim stanjem. *Ovo specifikacija ne navodi; tehnička zaštita iz pregleda koda.*

## Preostali rad

- ST-009: HTTP endpointi za izmenu materijala, dodavanje spoljne veze, objavu, povlačenje i detalje materijala za studenta (sada samo ConsoleUi ili aplikacioni sloj).
- ST-009: preuzimanje priloga u konzolnom scenariju (`AttachmentDownloadView` postoji i testiran je, ali nije uključen u `St009St010Scenario`).
- ST-009, ST-010: provera da je nalog nastavnog osoblja aktivan (sada se proverava samo aktivno angažovanje).
- ST-010: promena redosleda materijala.
- ST-010: kada se uvede baza, automatski ponovni pokušaj sa istim nazivom za `fascikla.redosled_zauzet` (sada korisnik sam ponavlja zahtev).
- Trajno skladište (baza) po zajedničkoj odluci projekta.

## Zavisnosti od drugih delova

| Deo | Šta je potrebno | Za šta |
| --- | --- | --- |
| ST-002 Prijava | identitet prijavljenog korisnika | svaka operacija nad materijalima |
| ST-005 Nastavnici i saradnici | da li je korisnik osoblje izvođenja | uređivanje materijala i fascikli |
| ST-006 Upis studenata | da li je student član izvođenja | pregled i preuzimanje |
| ST-004 / ST-005 Izvođenje | izvođenje predmeta i njegov identifikator | materijal i fascikla pripadaju izvođenju |
