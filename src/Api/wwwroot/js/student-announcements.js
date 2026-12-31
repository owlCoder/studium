// US-8.9: obaveštenja izvođenja za studenta: naslov, tekst, autor i datum (dd.MM.yyyy. HH:mm).
// Lista dolazi sa GET /api/obavestenja (US-8.6); token ide samo u zaglavlje, ID studenta se ne šalje.
// Ne baca izuzetke i ne koristi null: neuspelo učitavanje je posebno stanje, različito od prazne liste.
import { formatLocalDateTime } from "./date-format.js";

// Zamena za odgovor kada server nije dostupan (fetch odbije obećanje).
const UNREACHABLE = Object.freeze({ ok: false, status: 0 });

// Zamena za telo odgovora koje nije ispravan JSON.
const NOT_A_LIST = Object.freeze({});

export const EMPTY_TEXT = "Za ovaj predmet još nema obaveštenja.";
export const FAILED_TEXT = "Obaveštenja trenutno nije moguće učitati. Pokušajte ponovo kasnije.";

/**
 * @param {string} token token sesije iz US-7.5
 * @param {string} offeringId izvođenje iz adrese stranice
 * @param {typeof fetch} fetchFn zamenjiv u testovima
 * @returns {Promise<{ ok: boolean, status: number, items: object[] }>}
 */
export async function loadStudentAnnouncements(token, offeringId, fetchFn = globalThis.fetch) {
    const response = await fetchFn("/api/obavestenja", {
        headers: { Accept: "application/json", Authorization: `Bearer ${token}` }
    }).then(result => result, () => UNREACHABLE);

    if (!response.ok) {
        return { ok: false, status: response.status, items: [] };
    }

    const body = await response.json().then(data => data, () => NOT_A_LIST);
    if (!Array.isArray(body)) {
        return { ok: false, status: response.status, items: [] };
    }

    const wanted = offeringId.toLowerCase();
    const items = body
        .filter(item => isObject(item) && text(item.offeringId).toLowerCase() === wanted)
        .map(toAnnouncementModel);
    return { ok: true, status: response.status, items };
}

export function toAnnouncementModel(item) {
    return {
        title: text(item.title),
        body: text(item.body),
        author: text(item.authorName),
        date: formatLocalDateTime(item.publishedAt)
    };
}

/**
 * @param {Element} list mesto za obaveštenja
 * @param {Element} status poruka o stanju (prazno ili neuspeh)
 * @param {{ ok: boolean, items: object[] }} result rezultat loadStudentAnnouncements
 */
export function renderStudentAnnouncements(list, status, result, doc = globalThis.document) {
    if (!result.ok) {
        list.replaceChildren();
        showStatus(status, "error", FAILED_TEXT);
        return;
    }

    if (result.items.length === 0) {
        list.replaceChildren();
        showStatus(status, "empty", EMPTY_TEXT);
        return;
    }

    status.hidden = true;
    status.setAttribute("data-state", "loaded");
    list.replaceChildren(...result.items.map(item => createAnnouncementItem(item, doc)));
}

function createAnnouncementItem(item, doc) {
    const article = doc.createElement("article");
    article.className = "student-announcement";

    const title = doc.createElement("h3");
    title.className = "student-announcement__title";
    title.textContent = item.title;

    const meta = doc.createElement("p");
    meta.className = "student-announcement__meta";
    meta.textContent = item.date === "" ? item.author : `${item.author} · ${item.date}`;

    const body = doc.createElement("p");
    body.className = "student-announcement__body";
    body.textContent = item.body;

    article.append(title, meta, body);
    return article;
}

function showStatus(status, state, message) {
    status.textContent = message;
    status.setAttribute("data-state", state);
    status.hidden = false;
}

// Objekat (i niz), ali ne prazna vrednost: Object(x) vraća isti objekat samo kada x jeste objekat.
function isObject(value) {
    return typeof value === "object" && Object(value) === value;
}

function text(value) {
    return typeof value === "string" ? value : "";
}
