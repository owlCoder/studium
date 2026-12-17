import { formatLocalDateTime } from "./date-format.js";

export const PAGE_LINK_LABELS = {
    izvodjenje: "Otvori predmet",
    announcements: "Obaveštenja",
    materials: "Materijali",
    assignments: "Zadaci",
    studentAssignments: "Zadaci"
};

const TASK_LABELS = {
    assignment: "Zadatak"
};

// Zamjena za odgovor kada server nije dostupan (fetch odbije obećanje), kao u home-api.js.
const UNREACHABLE = Object.freeze({ status: 0, ok: false });


export function isSafeRelativeHref(href) {
    return typeof href === "string" && /^\/(?![\/\\])[^\s\\]*$/.test(href);
}


export function toLinkModels(offering) {
    if (!offering || typeof offering !== "object") {
        return { pageLinks: [], taskLinks: [] };
    }

    const seen = new Set();

    const pageLinks = [];
    for (const link of asArray(offering.links)) {
        const label = PAGE_LINK_LABELS[link?.rel];
        if (label === undefined || !isSafeRelativeHref(link.href) || seen.has(link.href)) {
            continue; 
        }
        seen.add(link.href);
        pageLinks.push({ rel: link.rel, label, href: link.href });
    }

    const taskLinks = [];
    for (const task of asArray(offering.openTasks)) {
        if (!isSafeRelativeHref(task?.href) || seen.has(task.href)) {
            continue;
        }
        seen.add(task.href);

        const name = TASK_LABELS[task.activityType] ?? "Obaveza";
        const deadline = deadlineLabel(task.deadline);
        const label = deadline === "" ? name : `${name}, rok ${deadline}`;
        taskLinks.push({ label, href: task.href, ariaLabel: `Otvori: ${label}` });
    }

    return { pageLinks, taskLinks };
}


// Da li izvođenje ima bar jednu vezu; kartica bez veza nema blok sa vezama.
export function hasOfferingLinks(offering) {
    const { pageLinks, taskLinks } = toLinkModels(offering);
    return pageLinks.length > 0 || taskLinks.length > 0;
}

export function createOfferingLinks(offering, doc = globalThis.document) {
    const { pageLinks, taskLinks } = toLinkModels(offering);

    const nav = doc.createElement("nav");
    nav.className = "offering-card__links";
    nav.setAttribute("aria-label", `Veze: ${offering?.courseName ?? "predmet"}`);

    if (pageLinks.length > 0) {
        const list = doc.createElement("ul");
        list.className = "offering-card__link-list";
        list.append(...pageLinks.map(link =>
            createLinkItem(doc, link.label, link.href, link.label, link.rel !== "studentAssignments")));
        nav.append(list);
    }

    if (taskLinks.length > 0) {
        const heading = doc.createElement("p");
        heading.className = "offering-card__tasks-title";
        heading.textContent = "Otvoreni zadaci";

        const list = doc.createElement("ul");
        list.className = "offering-card__task-list";
        list.append(...taskLinks.map(link => createLinkItem(doc, link.label, link.href, link.ariaLabel)));

        nav.append(heading, list);
    }

    return nav;
}


/**
 * Otvara vezu ka sadržaju. Ne baca izuzetke: svaki ishod vraća kao objekat, pa pozivalac provjerava polje ok.
 *
 * @returns {Promise<{ ok: true, content: object } | { ok: false, status: number, message: string, isUnauthorized: boolean }>}
 */
export async function openContentLink(href, sessionToken, fetchFn = globalThis.fetch) {
    if (!isSafeRelativeHref(href)) {
        return failure(400, "Veza nije ispravna.");
    }
    if (typeof sessionToken !== "string" || sessionToken.trim().length === 0) {
        return failure(401, "Niste prijavljeni.");
    }

    const response = await fetchFn(href, {
        method: "GET",
        headers: {
            Accept: "application/json",
            Authorization: `Bearer ${sessionToken.trim()}`
        },
        cache: "no-store"
    }).catch(() => UNREACHABLE);

    if (response === UNREACHABLE) {
        return failure(0, "Server nije dostupan.");
    }
    if (response.status === 401) {
        return failure(401, "Sesija ne važi. Prijavite se ponovo.");
    }
    if (response.status === 403 || response.status === 404) {
        return failure(response.status, "Ovaj sadržaj nije dostupan ili nemate pristup.");
    }
    if (!response.ok) {
        return failure(response.status, "Sadržaj trenutno nije dostupan.");
    }

    const content = await response.json().catch(() => undefined);
    if (content === undefined) {
        return failure(response.status, "Sadržaj trenutno nije dostupan.");
    }

    return { ok: true, content };
}

export function attachContentLinks({ container, output, getToken, onUnauthorized = () => {}, fetchFn = globalThis.fetch }) {
    function show(message) {
        output.textContent = message;
        output.hidden = message.length === 0;
    }

    async function open(href) {
        const result = await openContentLink(href, getToken(), fetchFn);
        if (result.ok) {
            show(describeOpenedContent(result.content));
            return;
        }
        if (result.isUnauthorized) {
            onUnauthorized();
        }
        show(result.message);
    }

    container.addEventListener("click", event => {
        const link = event.target?.closest?.("a[data-content-link]");
        if (!link) {
            return;
        }
        event.preventDefault();
        return open(link.getAttribute("href"));
    });

    return { open };
}


export function describeOpenedContent(content) {
    if (content?.activityId) {
        const deadline = deadlineLabel(content.deadline);
        return deadline === "" ? "Otvoren zadatak." : `Otvoren zadatak, rok ${deadline}.`;
    }
        if (content?.area && content?.courseName) {
        const label = PAGE_LINK_LABELS[content.area] ?? content.area;
        return `Otvoreno: ${label}, ${content.courseName} (${content.academicYear}).`;
    }

    if (content?.courseName) {
        return `Otvoren predmet: ${content.courseName} (${content.academicYear}).`;
    }
    return "Sadržaj je otvoren.";
}

function createLinkItem(doc, text, href, ariaLabel, openInline = true) {
    const item = doc.createElement("li");
    const anchor = doc.createElement("a");
    anchor.className = "offering-card__link";
    anchor.setAttribute("href", href);
    if (openInline) {
        anchor.setAttribute("data-content-link", "true");
    }
    anchor.setAttribute("aria-label", ariaLabel);
    anchor.textContent = text;
    item.append(anchor);
    return item;
}

// Rok u formatu dd.MM.yyyy. HH:mm; prazan tekst kada rok nije ispravan datum.
function deadlineLabel(value) {
    if (value === null || value === undefined || value === "") {
        return "";
    }
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? "" : formatLocalDateTime(date);
}

function failure(status, message) {
    return { ok: false, status, message, isUnauthorized: status === 401 };
}

function asArray(value) {
    return Array.isArray(value) ? value : [];
}
