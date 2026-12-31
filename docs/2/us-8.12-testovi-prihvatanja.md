\# US-8.12 Testovi prihvatanja ST-008 (tim 2, Sprint 4)



Kao vlasnik proizvoda, želim da proverim ceo tok od nacrta do povlačenja, kako bih znao da je ST-008 gotov. Testovi rade nad pravim komponentama US-8.1–US-8.6, sa sintetičkim podacima u privremenim JSON fajlovima.



| Kriterijum | Gde je urađeno | Test |

| --- | --- | --- |

| Test: nacrt → objava → izmena → povlačenje sa proverom vremena | posle svakog koraka čita se sačuvan zapis i proveravaju stanje i vremena; sat se pomera po sat vremena između koraka | `St008AcceptanceTests.NacrtObjavaIzmenaPovlacenje\_BeleziVremeSvakogKoraka` |

| Test: student vidi objavljena od najnovijeg | dva objavljena (dan razmaka) i jedan nacrt na ERS-u; student upisan na ERS | `St008AcceptanceTests.StudentVidiObjavljenaOdNajnovijeg` |

| Test: student drugog izvođenja ne vidi obaveštenja | obaveštenje objavljeno na ERS-u; student upisan samo na OIB | `St008AcceptanceTests.StudentDrugogIzvodjenjaNeVidiObavestenja` |

| Zapisati rezultate testova u izveštaj sprinta | ovaj dokument, odeljak „Rezultati” | — |



\## Tok koji se proverava



```mermaid

stateDiagram-v2

&#x20;   \[\*] --> Nacrt: US-8.2, 09:00 (createdAt)

&#x20;   Nacrt --> Objavljeno: US-8.3, 10:00 (publishedAt, updatedAt)

&#x20;   Objavljeno --> Objavljeno: izmena US-8.5, 11:00 (updatedAt)

&#x20;   Objavljeno --> Povučeno: US-8.3, 12:00 (updatedAt)

&#x20;   Povučeno --> \[\*]

```



Šta prvi test proverava posle svakog koraka (1.12.2026, UTC):



| Korak | Stanje | `CreatedAt` | `PublishedAt` | `UpdatedAt` |

| --- | --- | --- | --- | --- |

| nacrt | Nacrt | 09:00 | nije postavljeno | — |

| objava | Objavljeno | — | 10:00 | 10:00 |

| izmena | Objavljeno, nov naslov | 09:00 | 10:00 | 11:00 |

| povlačenje | Povučeno | — | 10:00 | 12:00 |



Izmena menja samo `UpdatedAt`, a vreme nastanka i vreme objave ostaju. Povlačenje ne briše zapis i čuva vreme objave.



\## Komponente u testu



| Komponenta | Story | Autor |

| --- | --- | --- |

| `Announcement`, `JsonAnnouncementRepository` | US-8.1 | Mateja |

| `CreateAnnouncementDraftHandler` | US-8.2 | Marko |

| `PublishAnnouncementHandler`, `WithdrawAnnouncementHandler` | US-8.3 | Svetislav |

| `StaffAnnouncementAccess` | US-8.4 | Tamara |

| `EditAnnouncementHandler` | US-8.5 | Dijana |

| `ListStudentAnnouncementsHandler` | US-8.6 | Milena |

| `JsonStudentOfferingsReader`, `InMemoryStaffOfferingsReader` | US-7.1, US-7.2 | Mateja, Marko |



Scenario: jedan nastavnik angažovan na ERS-u, jedan student upisan na ERS i jedan na OIB. Obaveštenja i upisi su u privremenim JSON fajlovima sa nasumičnim imenom, pa testovi ne diraju `src/Api/App\_Data` i ne zavise jedni od drugih. Sat (`TimeProvider`) pomera sam test, pa su vremena uvek ista. Jedini mock je port prava objave (US-8.4), koji za nastavnika ne utiče na ishod.



\## Pokretanje



```bash

dotnet test tests/Tests/Tests.csproj --filter "FullyQualifiedName\~St008AcceptanceTests"

```



\## Rezultati



| Polje | Vrednost |

| --- | --- |

| grana i commit | `feature/prikaz-i-zastita`, `c90c00f` |

| datum | 28.12.2026. |

| okruženje | Windows, .NET 8, Visual Studio Test Explorer |



| Test | Rezultat |

| --- | --- |

| `NacrtObjavaIzmenaPovlacenje\_BeleziVremeSvakogKoraka` | prošao |

| `StudentVidiObjavljenaOdNajnovijeg` | prošao |

| `StudentDrugogIzvodjenjaNeVidiObavestenja` | prošao |



Na istom commitu su prošli i svi ostali testovi u rešenju.



\## Ograničenja



\- Testovi rade na nivou servisa, bez HTTP-a. Zaštitu pristupa preko API-ja proveravaju testovi US-8.11.

\- Podaci su sintetički; asistent podatke za pokretanje aplikacije vraća seed skriptom iz README-a.



\## Zaključak



Sva tri kriterijuma US-8.12 su ispunjena: ceo tok od nacrta do povlačenja beleži ispravna vremena, student dobija samo objavljena obaveštenja svog izvođenja od najnovijeg, a student drugog izvođenja ih ne vidi.

