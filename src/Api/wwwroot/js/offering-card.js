// US-7.7: komponenta kartice izvođenja za studenta.
//
// Kartica prikazuje naziv predmeta i akademsku godinu jednog izvođenja iz odgovora
// GET /pocetna (polje "enrolled"). Podaci se upisuju isključivo kroz textContent,
// nikad kroz innerHTML, pa naziv predmeta ne može da ubaci HTML ili skriptu u stranicu.
//
//  Ostali treba da dodaju svoje elemente u tijelo kartice (.offering-card__body):
//  US-7.8 oznaka uloge, US-7.9 bedž otvorenih aktivnosti i US-7.10 veze ka sadržaju su urađeni.
import { createOfferingLinks, hasOfferingLinks } from "./offering-links.js";

const CARD_CLASS = "offering-card";
const INVALID_OFFERING = Object.freeze({ ok: false, error: "OfferingInvalid" });

/**
 * Proverava podatke jednog izvođenja i priprema tekst koji kartica prikazuje.
 * Ne zavisi od DOM-a, pa se testira bez pregledača.
 * Za neispravne podatke vraća { ok: false, error } (bez null i bez izuzetaka), pa se ta kartica samo preskače.
 *
 * @param {{ offeringId: string, courseName: string, academicYear: string }} offering
 * @returns {{ ok: true, id: string, title: string, yearLabel: string, ariaLabel: string } | {ok: false, error: string}}
 */
export function toOfferingCardModel(offering) {
    if (!offering || typeof offering !== "object") {
        return INVALID_OFFERING;
    }

    const id = requireText(offering.offeringId);
    const title = requireText(offering.courseName);
    const academicYear = requireText(offering.academicYear);

    if (id === "" || title === "" || academicYear === "") {
        return INVALID_OFFERING;
    }
    return {
        ok: true,
        id,
        title,
        yearLabel: `Akademska godina ${academicYear}`,
        ariaLabel: `${title}, akademska godina ${academicYear}`,
        roleLabel: optionalText(offering.roleLabel),
        // US-7.9: broj otvorenih obaveza za bedž; 0 znači da se bedž ne prikazuje (0 ili nema broja).
        openActivities: badgeCount(offering.openActivities)
    };
}
/**
 * US-7.9: tekst bedža za čitače ekrana i tooltip, sa ispravnim oblikom reči.
 * 1 → "1 otvorena obaveza", 2–4 → "otvorene obaveze", ostalo (i 11–14) → "otvorenih obaveza".
 *
 * @param {number} count broj veći od nule
 * @returns {string}
 */
export function openActivitiesLabel(count) {
    const lastTwo = count % 100;
    const last = count % 10;
    if (last === 1 && lastTwo !== 11) {
        return `${count} otvorena obaveza`;
    }
    if (last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14)) {
        return `${count} otvorene obaveze`;
    }
    return `${count} otvorenih obaveza`;
}

/**
 * Pravi element kartice za jedno izvođenje.
 *
 * @param {object} offering jedan element liste "enrolled" iz GET /pocetna
 * @param {Document} doc dokument u kom se pravi element (u testovima zamenski)
 * @returns {HTMLElement} element <li> spreman za listu kartica, za neispravne podatke prazan <li>
 */
export function createOfferingCard(offering, doc = globalThis.document) {
    const model = toOfferingCardModel(offering);
    if (!model.ok) {
        return doc.createElement("li");
    }
    const titleId = `offering-${model.id}-title`;

    const item = doc.createElement("li");
    item.className = `${CARD_CLASS}-item`;

    const card = doc.createElement("article");
    card.className = CARD_CLASS;
    card.setAttribute("data-offering-id", model.id);
    card.setAttribute("aria-labelledby", titleId);

    const body = doc.createElement("div");
    body.className = `${CARD_CLASS}__body`;

    const title = doc.createElement("h3");
    title.className = `${CARD_CLASS}__title`;
    title.id = titleId;
    title.textContent = model.title;

    const year = doc.createElement("p");
    year.className = `${CARD_CLASS}__year`;
    year.textContent = model.yearLabel;

    body.append(title, year);
    if (model.roleLabel !== "")
    {
        const role = doc.createElement("p");
        role.className = `${CARD_CLASS}__role`;
        role.textContent = model.roleLabel;
        body.append(role);
        card.setAttribute("data-role", model.roleLabel);

        // US-8.7: osoblje sa kartice otvara formu za pisanje obaveštenja tog izvođenja.
        const write = doc.createElement("a");
        write.className = `${CARD_CLASS}__link`;
        write.href = `/obavestenje.html?izvodjenje=${encodeURIComponent(model.id)}`;
        write.textContent = "Novo obaveštenje";
        body.append(write);
    }
    else {
        // US-8.9: student sa kartice otvara obaveštenja tog izvođenja.
        const read = doc.createElement("a");
        read.className = `${CARD_CLASS}__link`;
        read.setAttribute("href", `/obavestenja.html?izvodjenje=${encodeURIComponent(model.id)}`);
        read.textContent = "Obaveštenja predmeta";
        body.append(read);
    }

    // US-7.10: veze ka stranici izvođenja i ka svakom otvorenom zadatku.
    if (hasOfferingLinks(offering)) {
        body.append(createOfferingLinks(offering, doc));
    }

    // US-7.9: bedž sa brojem otvorenih obaveza; kada je broj 0, bedža nema.
    if (model.openActivities > 0) {
        const label = openActivitiesLabel(model.openActivities);
        const badge = doc.createElement("span");
        badge.className = `${CARD_CLASS}__badge`;
        badge.textContent = String(model.openActivities);
        badge.setAttribute("aria-label", label);
        badge.setAttribute("title", label);
        card.setAttribute("data-open-activities", String(model.openActivities));
        card.append(badge);
    }
    card.append(body);
    item.append(card);
    return item;
}


/**
 * Prikazuje kartice u listi. Postojeći sadržaj liste se zamenjuje,
 * pa ponovno učitavanje ne pravi duplikate. Neispravna izvodjenja se preskacu, vrijednost koja nije niz se tretira kao prazna lista (bez izuzetaka).
 *
 * @param {HTMLElement} list element <ul> za kartice
 * @param {object[]} offerings lista "enrolled" iz GET /pocetna
 * @param {Document} doc
 * @returns {number} broj prikazanih kartica
 */
export function renderOfferingCards(list, offerings, doc = globalThis.document) {
    const items = Array.isArray(offerings) ? offerings : [];
    const cards = items
        .filter(offering => toOfferingCardModel(offering).ok)
        .map(offering => createOfferingCard(offering, doc));
    list.replaceChildren(...cards);
    return cards.length;
}

function badgeCount(value) {
    return Number.isInteger(value) && value > 0 ? value : 0;
}
function optionalText(value)
{
    return typeof value === "string" && value.trim().length > 0 ? value.trim() : "";
}

function requireText(value) {
    return typeof value === "string" ? value.trim() : "";
}
