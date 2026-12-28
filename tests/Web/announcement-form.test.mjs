// US-8.7: forma za pisanje obaveštenja. Pokretanje: node --test "tests/Web/*.test.mjs"
import { test } from "node:test";
import assert from "node:assert/strict";
import { fakeDocument } from "./fake-dom.mjs";
import { createAnnouncementForm } from "../../src/Api/wwwroot/js/announcement-form.js";

// Lažna stranica i lažni server: svaki poziv servera uspije i zapiše se u calls.
function setup(title, body) {
    const ui = {};
    for (const name of ["title", "body", "titleError", "bodyError", "status", "saveButton",
        "publishButton", "withdrawButton", "confirmPanel", "confirmYes", "confirmNo"]) {
        ui[name] = fakeDocument.createElement("div");
    }
    ui.title.value = title;
    ui.body.value = body;

    const calls = [];
    const answer = (name, id) => { calls.push(name); return Promise.resolve({ ok: true, status: 200, error: "", id }); };
    const api = {
        saveDraft: () => answer("saveDraft", "a1"),
        publish: () => answer("publish", ""),
        withdraw: () => answer("withdraw", "")
    };
    return { ui, calls, form: createAnnouncementForm(ui, api, "of1") };
}

test("prazna polja: greška ispod svakog polja, ništa se ne šalje", async () => {
    const { ui, calls, form } = setup(" ", "");

    await form.save();

    assert.equal(ui.titleError.textContent, "Unesite naslov.");
    assert.equal(ui.bodyError.textContent, "Unesite tekst obaveštenja.");
    assert.deepEqual(calls, []);
});

test("Objavi: sačuva pa objavi, zaključa formu i pokaže Povuci", async () => {
    const { ui, calls, form } = setup("Kolokvijum", "U petak.");

    await form.publish();

    assert.deepEqual(calls, ["saveDraft", "publish"]);
    assert.equal(ui.title.disabled, true);
    assert.equal(ui.withdrawButton.hidden, false);
});

test("Povuci: Odustani ne povlači, Da povlači", async () => {
    const { ui, calls, form } = setup("Kolokvijum", "U petak.");

    ui.withdrawButton.click();
    assert.equal(ui.confirmPanel.hidden, false);
    ui.confirmNo.click();
    assert.equal(ui.confirmPanel.hidden, true);
    assert.deepEqual(calls, []);

    await form.withdraw();
    assert.deepEqual(calls, ["withdraw"]);
    assert.equal(ui.status.textContent, "Obaveštenje je povučeno.");
});