import { formatLocalDateTime } from "./date-format.js";
import { openContentLink } from "./offering-links.js";

const params = new URLSearchParams(window.location.search);
const offering = params.get("izvodjenje");
const assignmentId = params.get("zadatak");
const output = document.getElementById("assignments");
const status = document.getElementById("assignment-status");
const listUrl = `/zadaci.html?izvodjenje=${encodeURIComponent(offering)}`;
const statusLabels = { Published: "Objavljen", Closed: "Zatvoren" };

function element(tag, text) {
    const node = document.createElement(tag);
    node.textContent = text;
    return node;
}

function link(text, href) {
    const anchor = element("a", text);
    anchor.href = href;
    return anchor;
}

function renderAssignment(assignment, showDetails) {
    const article = element("article", "");
    const heading = element("h2", "");
    if (showDetails) {
        heading.textContent = assignment.title;
    } else {
        heading.append(link(assignment.title, `${listUrl}&zadatak=${encodeURIComponent(assignment.id)}`));
    }
    article.append(heading);
    if (showDetails && assignment.descriptionEditedAt) {
        const editedAt = assignment.descriptionEditedAt;
        const time = element("time", formatLocalDateTime(editedAt, true));
        time.dateTime = editedAt;
        const marker = element("p", "");
        marker.append(element("strong", "Poslednja izmena opisa: "), time);
        article.append(marker);
    }
    article.append(
        element("p", assignment.description),
        element("p", `Status: ${statusLabels[assignment.status]}`),
        element("p", `Rok za predaju: ${assignment.deadline ? formatLocalDateTime(assignment.deadline) : "Nije zadat"}`)
    );
    if (showDetails) {
        const instructions = element("p", assignment.instructions);
        instructions.style.whiteSpace = "pre-wrap";
        article.append(element("h3", "Uputstvo"), instructions);
    }
    return article;
}

async function load() {
    const guid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
    if (!guid.test(offering ?? "") || (assignmentId !== null && !guid.test(assignmentId))) {
        status.textContent = "Veza nije ispravna.";
        return;
    }

    const endpoint = `/api/student/izvodjenja/${offering}/assignments`;
    const token = sessionStorage.getItem("studium.sessionToken");
    status.textContent = "Učitavanje…";
    const result = await openContentLink(assignmentId === null ? endpoint : `${endpoint}/${assignmentId}`, token);
    if (!result.ok) {
        status.textContent = result.message;
        return;
    }
    if (assignmentId === null) {
        const assignments = result.content;
        output.replaceChildren(...assignments.map(assignment => renderAssignment(assignment, false)));
        status.textContent = assignments.length === 0 ? "Nema dostupnih zadataka za ovo izvođenje." : "";
    } else {
        output.replaceChildren(link("Nazad na zadatke", listUrl), renderAssignment(result.content, true));
        status.textContent = "";
    }
}

load();
