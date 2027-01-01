using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-009 (nastavni materijali) i ST-010 (organizacija nastavnih materijala)
/// nad sintetičkim podacima u memoriji: kreiranje i izmena materijala, otpremanje priloga,
/// spoljne veze, kreiranje fascikle u korenu izvođenja, kreiranje podfascikle, promena redosleda, premeštanje i uklanjanje prazne fascikle u prikazu strukture, kreiranje materijala u izabranoj fascikli, struktura fascikli i materijala, sadržaj fascikle sa putanjom, objava materijala iz liste za nastavnika,
/// lista i struktura materijala za studenta, sadržaj fascikle sa putanjom za studenta i povlačenje materijala sa potvrdom.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-009-010</c>.
/// Stvarna provera osoblja (ST-005) i prijava (ST-002) još nisu integrisane.
/// </summary>
public static class St009St010Scenario
{
    public static async Task RunAsync()
    {
        // ST-009, US-02: forma za izmenu naziva i opisa nad sintetičkim materijalom u memoriji.
        // Podaci se ne čuvaju trajno; provera nastavnika izvođenja (ST-005) nije uključena.
        Console.WriteLine("STUDIUM | ST-009 + ST-010: nastavni materijali i njihova organizacija (sintetički podaci u memoriji)");

        // Materijali i fascikle dele skladište, pa se provera i izmena rade pod istim zaključavanjem (US-10).
        var materialStore = new InMemoryMaterialStore();
        var materials = new InMemoryMaterialRepository(materialStore);
        var folders = new InMemoryMaterialFolderRepository(materialStore);
        var demoMaterial = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", "Uvod u predmet");
        // IMaterialRepository.AddAsync vraća MaterialResult (ADR-0005); neuspeh se ne sme prećutati.
        var demoAdded = await materials.AddAsync(demoMaterial);
        if (demoAdded.IsFailure)
        {
            Console.WriteLine($"Demonstracioni materijal nije sačuvan: {demoAdded.Error.Message}");
            return;
        }

        // ST-009: forma za unos naziva i opisa novog materijala.
        // Sintetički nastavnik je angažovan na sintetičkom izvođenju samo za ovu demonstraciju;
        // stvarna provera osoblja (ST-005) i prijava (ST-002) još nisu integrisane.
        var demoTeacherId = Guid.NewGuid();
        var demoOfferingId = Guid.NewGuid();
        var createStaffChecker = new InMemoryOfferingStaffChecker(
            [(demoTeacherId, demoOfferingId), (demoTeacherId, demoMaterial.CourseOfferingId)]);
        var createForm = new CreateMaterialForm(
            new GetMaterialStructureForStaffHandler(materials, folders, createStaffChecker),
            new CreateMaterialHandler(materials, folders, createStaffChecker),
            Console.In,
            Console.Out);
        await createForm.RunAsync(demoTeacherId, demoOfferingId);
        Console.WriteLine();

        // Forme ne čitaju repozitorijume, nego podatke materijala dobijaju kroz ovaj upit,
        // koji prvo proverava pravo nastavnog osoblja (ADR-0005).
        var attachments = new InMemoryMaterialAttachmentRepository();
        var externalLinks = new InMemoryMaterialExternalLinkRepository();
        var getMaterialForStaff = new GetMaterialForStaffHandler(
            materials,
            externalLinks,
            attachments,
            new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)]));

        // Sintetički nastavnik je angažovan na izvođenju demonstracionog materijala.
        var editForm = new EditMaterialDetailsForm(
            getMaterialForStaff,
            new UpdateMaterialDetailsHandler(
                materials,
                new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)]),
                TimeProvider.System),
            Console.In,
            Console.Out);
        await editForm.RunAsync(demoTeacherId, demoMaterial.Id);

        // ST-009, US-04: izbor i slanje datoteka u materijal, sa prikazom liste priloga.
        // Sintetički nastavnik je angažovan na izvođenju demonstracionog materijala samo za ovu
        // demonstraciju. Prilozi se čuvaju u privremenom direktorijumu, a podaci o njima u memoriji.
        // Pravila tipa i veličine su ista kao u src/Api/appsettings.json (ADR-0002).
        Console.WriteLine();
        var attachmentStorage = new LocalDiskAttachmentFileStorage(
            Path.Combine(Path.GetTempPath(), "studium-consoleui-attachments"));
        var attachmentPolicy = AttachmentUploadPolicy.Create(
            [".pdf", ".docx", ".pptx", ".xlsx", ".txt", ".png", ".jpg", ".jpeg", ".zip"],
            20L * 1024 * 1024).Value;
        var uploadForm = new UploadAttachmentsForm(
            new UploadMaterialAttachmentsHandler(
                materials,
                attachments,
                new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)]),
                attachmentPolicy,
                new AttachFileToMaterialHandler(materials, attachments, attachmentStorage, attachmentPolicy)),
            getMaterialForStaff,
            attachmentPolicy,
            Console.In,
            Console.Out);
        await uploadForm.RunAsync(demoTeacherId, demoMaterial.Id);

        // ST-009, US-03: unos spoljne veze u demonstracioni materijal i prikaz liste veza.
        // Veze se čuvaju samo u memoriji; sintetički nastavnik je angažovan na izvođenju materijala.
        Console.WriteLine();
        var addLinkHandler = new AddMaterialExternalLinkHandler(
            materials,
            externalLinks,
            new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)]));
        var enteredLink = new ExternalLinkField(Console.In, Console.Out).Read(demoMaterial.Id);
        if (enteredLink.IsSuccess)
        {
            var addedLink = await addLinkHandler.HandleAsync(
                new AddMaterialExternalLinkCommand(demoTeacherId, demoMaterial.Id, enteredLink.Value.Url.AbsoluteUri));
            Console.WriteLine(addedLink.IsSuccess
                ? "Veza je sačuvana."
                : $"Veza nije sačuvana: {addedLink.Error.Message}");
        }
        new ExternalLinkListView(Console.Out).Show(
            demoMaterial.Id,
            await externalLinks.ListByMaterialAsync(demoMaterial.Id));

        // ST-009, US-07: uklanjanje priloga ili spoljne veze uz potvrdu (podrazumevano „ne“).
        // Uklanjanje priloga briše i njegovu datoteku iz skladišta.
        Console.WriteLine();
        var removeStaffChecker = new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)]);
        var removeSourceForm = new RemoveMaterialSourceForm(
            getMaterialForStaff,
            new RemoveMaterialAttachmentHandler(materials, attachments, attachmentStorage, removeStaffChecker),
            new RemoveMaterialExternalLinkHandler(materials, externalLinks, removeStaffChecker),
            Console.In,
            Console.Out);
        await removeSourceForm.RunAsync(demoTeacherId, demoMaterial.Id);

        // ST-010, US-01: forma za unos naziva nove fascikle u korenu izvođenja.
        // Fascikla „Predavanja” se pravi unapred, da bi mogao da se proba i zauzet naziv.
        // Sintetički nastavnik je angažovan na izvođenju demonstracionog materijala.
        Console.WriteLine();
        Console.WriteLine("ST-010: organizacija nastavnih materijala");
        var createFolderHandler = new CreateMaterialFolderHandler(
            folders,
            new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)]));
        var demoFolder = await createFolderHandler.HandleAsync(
            new CreateMaterialFolderCommand(demoTeacherId, demoMaterial.CourseOfferingId, "Predavanja"));
        Console.WriteLine(demoFolder.IsSuccess
            ? $"Na izvođenju već postoji fascikla „{demoFolder.Value.Name}”."
            : $"Demonstraciona fascikla nije sačuvana: {demoFolder.Error.Message}");
        var createFolderForm = new CreateMaterialFolderForm(createFolderHandler, Console.In, Console.Out);
        await createFolderForm.RunAsync(demoTeacherId, demoMaterial.CourseOfferingId);

        // ST-010, preimenovanje foldera „Predavanja”; struktura ispod prikazuje novi naziv.
        var renameFolderForm = new RenameMaterialFolderForm(
            new RenameMaterialFolderHandler(
                folders,
                new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)])),
            Console.In,
            Console.Out);
        if (demoFolder.IsSuccess)
        {
            Console.WriteLine();
            await renameFolderForm.RunAsync(demoTeacherId, demoFolder.Value.Id);
        }

        // ST-010, US-05: ista forma za kreiranje, sada na izvođenju koje ima fascikle, pa nudi
        // i izbor fascikle. Novi materijal se vidi u izabranoj fascikli u strukturi ispod.
        Console.WriteLine();
        await createForm.RunAsync(demoTeacherId, demoMaterial.CourseOfferingId);

        // ST-010, US-06: akcija „Premesti u…” za demonstracioni materijal (fascikla ili koren).
        // Demonstracioni materijal je napravljen bez fascikle, pa je na početku u korenu.
        // Struktura ispod prikazuje materijal na novom mestu, sa istim identifikatorom.
        var folderStaffChecker = new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)]);
        var structureHandler = new GetMaterialStructureForStaffHandler(materials, folders, folderStaffChecker);
        Console.WriteLine();
        // Skladište vraća kopije, pa se materijal ponovo učitava da bi se video naziv posle izmene.
        var materialToMove = await materials.GetByIdAsync(demoMaterial.Id);
        if (materialToMove.IsFailure)
        {
            Console.WriteLine($"Demonstracioni materijal nije učitan: {materialToMove.Error.Message}");
            return;
        }
        Console.WriteLine($"Premeštanje materijala „{materialToMove.Value.Name}”.");
        var moveMaterialForm = new MoveMaterialForm(
            structureHandler,
            new MoveMaterialToFolderHandler(materials, folderStaffChecker),
            Console.In,
            Console.Out);
        await moveMaterialForm.RunAsync(demoTeacherId, demoMaterial.CourseOfferingId, demoMaterial.Id);

        // ST-010, US-04: struktura fascikli i materijala izvođenja za nastavnika,
        // sa opcijama za novu podfasciklu u izabranoj fascikli (US-02), za preimenovanje fascikle (US-03),
        // za pomeranje fascikle ili materijala gore ili dole (US-09), za premeštanje fascikle sa sadržajem (US-08)
        // ili materijala (US-06) i za uklanjanje prazne fascikle uz potvrdu (US-10, podrazumevano „ne”).
        Console.WriteLine();
        var removeFolderForm = new RemoveMaterialFolderForm(
            new RemoveMaterialFolderHandler(folders, folderStaffChecker),
            Console.In,
            Console.Out);
        var reorderFolderForm = new ReorderMaterialFolderForm(
            new ReorderMaterialFolderHandler(folders, folderStaffChecker),
            Console.Out);
        var moveFolderForm = new MoveMaterialFolderForm(
            new MoveMaterialFolderHandler(folders, folderStaffChecker),
            Console.In,
            Console.Out);
        await new StaffMaterialStructureForm(
            structureHandler,
            new StaffMaterialStructureActions(
                createFolderForm,
                renameFolderForm,
                removeFolderForm,
                reorderFolderForm,
                moveFolderForm,
                new ReorderMaterialForm(new ReorderMaterialHandler(materials, folderStaffChecker), Console.Out),
                moveMaterialForm),
            Console.In,
            Console.Out)
            .RunAsync(demoTeacherId, demoMaterial.CourseOfferingId);

        // ST-010, US-12: sadržaj jedne fascikle sa putanjom iznad njega; izbor dela putanje
        // vraća nastavnika u tu fasciklu ili u koren izvođenja.
        Console.WriteLine();
        var folderBrowser = new MaterialFolderBrowser(Console.In, Console.Out);
        await new StaffMaterialFolderContentForm(structureHandler, folderBrowser)
            .RunAsync(demoTeacherId, demoMaterial.CourseOfferingId);

        // ST-009, US-08: lista materijala izvođenja za nastavnika sa oznakom stanja i dugmetom
        // „Objavi” uz nacrt. Objava se odbija ako nekom prilogu nedostaje sačuvana datoteka.
        // Sintetički nastavnik je angažovan na izvođenju demonstracionog materijala.
        Console.WriteLine();
        var demoStaffChecker = new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)]);
        var staffMaterialList = new StaffMaterialListForm(
            new ListMaterialsForStaffHandler(materials, demoStaffChecker),
            new PublishMaterialHandler(materials, attachments, attachmentStorage, demoStaffChecker),
            Console.In,
            Console.Out);
        await staffMaterialList.RunAsync(demoTeacherId, demoMaterial.CourseOfferingId);

        // ST-009, US-10: lista materijala predmeta za studenta (naziv i kratak opis).
        // Sintetički student je upisan na izvođenje demonstracionog materijala samo za ovu
        // demonstraciju; stvarna članstva (ST-006) još nisu povezana. Prikazuje se samo
        // objavljen materijal, pa se nacrt iz forme za kreiranje ne vidi.
        // Ako nastavnik nije objavio materijal u listi iznad, demonstracija ga objavljuje ovde.
        Console.WriteLine();
        // Materijal se ponovo učitava, da objava ne pregazi izmene naziva, opisa i fascikle.
        var materialToPublish = await materials.GetByIdAsync(demoMaterial.Id);
        if (materialToPublish.IsFailure)
        {
            Console.WriteLine($"Demonstracioni materijal nije učitan: {materialToPublish.Error.Message}");
            return;
        }
        if (materialToPublish.Value.PublicationState == MaterialPublicationState.Draft)
        {
            materialToPublish.Value.Publish();
            var demoPublished = await materials.UpdateAsync(materialToPublish.Value);
            if (demoPublished.IsFailure)
            {
                Console.WriteLine($"Demonstracioni materijal nije objavljen: {demoPublished.Error.Message}");
                return;
            }
        }
        var demoStudentId = Guid.NewGuid();
        // Drugo sintetičko izvođenje bez materijala prikazuje prazno stanje (US-10, tačka 3).
        var demoEmptyOfferingId = Guid.NewGuid();
        var studentMemberships = new InMemoryMembershipReader(
        [
            new OfferingMembership(demoStudentId, demoMaterial.CourseOfferingId, MembershipKind.Student, true),
            new OfferingMembership(demoStudentId, demoEmptyOfferingId, MembershipKind.Student, true)
        ]);
        var studentMaterialList = new StudentMaterialListView(
            new ListPublishedMaterialsForStudentHandler(materials, studentMemberships),
            Console.Out);
        await studentMaterialList.ShowAsync(demoStudentId, demoMaterial.CourseOfferingId);
        await studentMaterialList.ShowAsync(demoStudentId, demoEmptyOfferingId);

        // ST-010, struktura za studenta: iste fascikle, samo objavljeni materijali; izbor rednog
        // broja materijala otvara njegove detalje.
        Console.WriteLine();
        var studentStructureHandler = new GetMaterialStructureForStudentHandler(materials, folders, studentMemberships);
        await new StudentMaterialStructureForm(
            studentStructureHandler,
            new MaterialDetailsView(
                new GetMaterialDetailsHandler(materials, externalLinks, attachments, studentMemberships),
                Console.Out),
            Console.In,
            Console.Out)
            .RunAsync(demoStudentId, demoMaterial.CourseOfferingId);

        // ST-010, US-12: sadržaj jedne fascikle za studenta; putanja ima samo njemu dostupne nivoe.
        Console.WriteLine();
        await new StudentMaterialFolderContentForm(studentStructureHandler, folderBrowser)
            .RunAsync(demoStudentId, demoMaterial.CourseOfferingId);

        // ST-009, US-09: nastavnik povlači objavljen materijal uz potvrdu; posle povlačenja
        // student ga više ne vidi u listi. Sintetički nastavnik je angažovan na izvođenju materijala.
        Console.WriteLine();
        var withdrawForm = new WithdrawMaterialForm(
            getMaterialForStaff,
            new WithdrawMaterialHandler(
                materials,
                new InMemoryOfferingStaffChecker([(demoTeacherId, demoMaterial.CourseOfferingId)])),
            Console.In,
            Console.Out);
        if (await withdrawForm.RunAsync(demoTeacherId, demoMaterial.Id))
        {
            Console.WriteLine();
            await studentMaterialList.ShowAsync(demoStudentId, demoMaterial.CourseOfferingId);
        }
    }
}
