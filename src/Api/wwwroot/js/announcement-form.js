// US-8.7: forma za pisanje obaveštenja: naslov i tekst, Sačuvaj nacrt, Objavi i Povuci uz potvrdu na stranici.

// Poruke za neuspjeh, po HTTP statusu (0 = server nije dostupan).
const MESSAGES = Object.freeze({
    0: "Server nije dostupan.",
    401: "Sesija ne važi. Prijavite se ponovo na početnoj strani.",
    403: "Nemate pravo na ovu radnju na ovom izvođenju."
});

/**
 * @param {object} ui elementi stranice (polja, greške, dugmad, potvrda, status)
 * @param {object} api saveDraft, publish i withdraw iz announcement-api.js
 * @param {string} offeringId izvođenje na kom se piše
 */
export function createAnnouncementForm(ui, api, offeringId) {
    let id = "";   // ID nacrta; prazan dok se prvi put ne sačuva

    // Greške uz polja (TitleRequired, BodyRequired) i poruka ispod forme.
    function show(errors, message) {
        ui.titleError.textContent = errors.includes("TitleRequired") ? "Unesite naslov." : "";
        ui.bodyError.textContent = errors.includes("BodyRequired") ? "Unesite tekst obaveštenja." : "";
        ui.status.textContent = message;
        ui.status.hidden = message.length === 0;
    }

    // Neuspjeh sa servera: greška polja ide uz polje, ostalo ispod forme.
    function fail(result) {
        if (result.error === "TitleRequired" || result.error === "BodyRequired") {
            return show([result.error], "");
        }
        show([], Object.hasOwn(MESSAGES, result.status) ? MESSAGES[result.status] : "Radnja nije uspjela.");
    }

    async function save() {
        const title = ui.title.value.trim();
        const body = ui.body.value.trim();
        const errors = [];
        if (title.length === 0) {
            errors.push("TitleRequired");
        }
        if (body.length === 0) {
            errors.push("BodyRequired");
        }
        if (errors.length > 0) {
            show(errors, "");
            return false;
        }

        const result = await api.saveDraft(offeringId, id, title, body);
        if (!result.ok) {
            fail(result);
            return false;
        }
        id = result.id.length > 0 ? result.id : id;   // POST vraća ID novog nacrta
        show([], "Nacrt je sačuvan.");
        return true;
    }

    async function publish() {
        if (!(await save())) {
            return;
        }
        const result = await api.publish(id);
        if (!result.ok) {
            return fail(result);
        }
        for (const element of [ui.title, ui.body, ui.saveButton, ui.publishButton]) {
            element.disabled = true;   // objavljeno se više ne mijenja iz ove forme
        }
        ui.withdrawButton.hidden = false;
        show([], "Obaveštenje je objavljeno.");
    }

    async function withdraw() {
        ui.confirmPanel.hidden = true;
        const result = await api.withdraw(id);
        if (!result.ok) {
            return fail(result);
        }
        ui.withdrawButton.hidden = true;
        show([], "Obaveštenje je povučeno.");
    }

    ui.saveButton.addEventListener("click", save);
    ui.publishButton.addEventListener("click", publish);
    ui.withdrawButton.addEventListener("click", () => { ui.confirmPanel.hidden = false; });  
    ui.confirmNo.addEventListener("click", () => { ui.confirmPanel.hidden = true; });
    ui.confirmYes.addEventListener("click", withdraw);

    return { save, publish, withdraw };
}
