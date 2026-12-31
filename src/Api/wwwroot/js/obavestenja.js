// US-8.9: ulaz stranice obavestenja.html (obaveštenja jednog izvođenja za studenta).
import { loadStudentAnnouncements, renderStudentAnnouncements } from "./student-announcements.js";
import { readToken } from "./session-token.js";

const params = new URLSearchParams(location.search);
const offeringId = params.has("izvodjenje") ? params.get("izvodjenje").trim() : "";
const token = readToken();
const list = document.getElementById("student-announcements");
const status = document.getElementById("student-announcements-status");

if (token.length === 0 || offeringId.length === 0) {
    status.textContent = token.length === 0 ? "Niste prijavljeni. Unesite token na početnoj strani." : "Nije izabrano izvođenje.";
    status.setAttribute("data-state", "error");
    status.hidden = false;
} else {
    status.textContent = "Učitavanje obaveštenja…";
    status.setAttribute("data-state", "loading");
    status.hidden = false;
    renderStudentAnnouncements(list, status, await loadStudentAnnouncements(token, offeringId));
}
