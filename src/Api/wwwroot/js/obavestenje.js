// US-8.7: ulaz stranice obavestenje.html
import { createAnnouncementApi } from "./announcement-api.js";
import { createAnnouncementForm } from "./announcement-form.js";
import { readToken } from "./session-token.js";

const params = new URLSearchParams(location.search);
const offeringId = params.has("izvodjenje") ? params.get("izvodjenje").trim() : "";
const token = readToken();
const byId = id => document.getElementById(`announcement-${id}`);

const ui = {
    title: byId("title"), body: byId("body"), titleError: byId("title-error"), bodyError: byId("body-error"),
    status: byId("status"), saveButton: byId("save"), publishButton: byId("publish"), withdrawButton: byId("withdraw"),
    confirmPanel: byId("confirm"), confirmYes: byId("confirm-yes"), confirmNo: byId("confirm-no")
};

createAnnouncementForm(ui, createAnnouncementApi(token), offeringId);

// Bez tokena ili izvođenja forma se ne može koristiti.
if (token.length === 0 || offeringId.length === 0) {
    ui.saveButton.disabled = true;
    ui.publishButton.disabled = true;
    ui.status.textContent = token.length === 0 ? "Niste prijavljeni. Unesite token na početnoj strani." : "Nije izabrano izvođenje.";
    ui.status.hidden = false;
}
