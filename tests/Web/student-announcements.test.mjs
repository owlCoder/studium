// US-8.9: prikaz obaveštenja studentu (učitavanje, prazna lista, neuspeh, format datuma).
import test from "node:test";
import assert from "node:assert/strict";
import { fakeDocument } from "./fake-dom.mjs";
import {
    EMPTY_TEXT,
    FAILED_TEXT,
    loadStudentAnnouncements,
    renderStudentAnnouncements
} from "../../src/Api/wwwroot/js/student-announcements.js";

const OFFERING = "33333333-0000-0000-0000-000000000001";
const OTHER = "33333333-0000-0000-0000-000000000002";

const kolokvijum = {
    id: "44444444-0000-0000-0000-000000000001",
    offeringId: OFFERING,
    title: "Kolokvijum",
    body: "Sala 3",
    authorName: "Ana Anić",
    publishedAt: "2026-12-03T14:30:00"
};

function respond(status, body) {
    return async () => ({ ok: status >= 200 && status < 300, status, json: async () => body });
}

function view() {
    const list = fakeDocument.createElement("div");
    const status = fakeDocument.createElement("p");
    status.hidden = true;
    return { list, status };
}

test("token ide samo u zaglavlje, a ID studenta se ne šalje", async () => {
    let seenUrl = "";
    let seenHeaders = {};
    const fetchFn = async (url, options) => {
        seenUrl = url;
        seenHeaders = options.headers;
        return { ok: true, status: 200, json: async () => [] };
    };

    await loadStudentAnnouncements("tajni-token", OFFERING, fetchFn);

    assert.equal(seenUrl, "/api/obavestenja");
    assert.equal(seenHeaders.Authorization, "Bearer tajni-token");
});

test("prikazuje naslov, tekst, autora i datum u formatu dd.MM.yyyy. HH:mm", async () => {
    const { list, status } = view();
    const result = await loadStudentAnnouncements("t", OFFERING, respond(200, [kolokvijum]));

    renderStudentAnnouncements(list, status, result, fakeDocument);

    const item = list.byClass("student-announcement");
    assert.equal(item.byClass("student-announcement__title").textContent, "Kolokvijum");
    assert.equal(item.byClass("student-announcement__body").textContent, "Sala 3");
    assert.equal(item.byClass("student-announcement__meta").textContent, "Ana Anić · 03.12.2026. 14:30");
    assert.equal(status.hidden, true);
});

test("prikazuje samo obaveštenja izabranog izvođenja", async () => {
    const { list, status } = view();
    const result = await loadStudentAnnouncements("t", OFFERING, respond(200, [kolokvijum, { ...kolokvijum, offeringId: OTHER, title: "Drugi predmet" }]));

    renderStudentAnnouncements(list, status, result, fakeDocument);

    assert.equal(list.children.length, 1);
    assert.equal(list.byClass("student-announcement__title").textContent, "Kolokvijum");
});

test("prazna lista daje poruku da obaveštenja nema", async () => {
    const { list, status } = view();
    const result = await loadStudentAnnouncements("t", OFFERING, respond(200, []));

    renderStudentAnnouncements(list, status, result, fakeDocument);

    assert.equal(result.ok, true);
    assert.equal(status.textContent, EMPTY_TEXT);
    assert.equal(status.getAttribute("data-state"), "empty");
    assert.equal(list.children.length, 0);
});

test("neuspelo učitavanje se razlikuje od prazne liste", async () => {
    const cases = [
        respond(500, {}),
        respond(401, {}),
        respond(200, { greska: "nije lista" }),
        async () => Promise.reject(new TypeError("server nije dostupan"))
    ];

    for (const fetchFn of cases) {
        const { list, status } = view();
        const result = await loadStudentAnnouncements("t", OFFERING, fetchFn);

        renderStudentAnnouncements(list, status, result, fakeDocument);

        assert.equal(result.ok, false);
        assert.equal(status.textContent, FAILED_TEXT);
        assert.equal(status.getAttribute("data-state"), "error");
        assert.equal(list.children.length, 0);
    }
});

test("neispravan JSON ne obara stranicu i prikazuje se kao neuspeh", async () => {
    const { list, status } = view();
    const fetchFn = async () => ({ ok: true, status: 200, json: async () => Promise.reject(new SyntaxError("nije JSON")) });

    renderStudentAnnouncements(list, status, await loadStudentAnnouncements("t", OFFERING, fetchFn), fakeDocument);

    assert.equal(status.getAttribute("data-state"), "error");
});

test("neispravni elementi liste i polja se preskaču ili prikazuju prazno", async () => {
    const { list, status } = view();
    const rows = [7, "tekst", [], { offeringId: OFFERING, title: 5, body: "Tekst", publishedAt: "nije datum" }];

    renderStudentAnnouncements(list, status, await loadStudentAnnouncements("t", OFFERING, respond(200, rows)), fakeDocument);

    assert.equal(list.children.length, 1);
    assert.equal(list.byClass("student-announcement__title").textContent, "");
    assert.equal(list.byClass("student-announcement__meta").textContent, "");
});

test("studentska kartica ima vezu ka obaveštenjima predmeta, kartica osoblja nema", async () => {
    const { createOfferingCard } = await import("../../src/Api/wwwroot/js/offering-card.js");
    const offering = { offeringId: OFFERING, courseName: "Elementi razvoja softvera", academicYear: "2026/27", openActivities: 0 };
    const isReadLink = element => element.textContent === "Obaveštenja predmeta";

    const student = createOfferingCard(offering, fakeDocument).find(isReadLink);
    const staff = createOfferingCard({ ...offering, roleLabel: "Nastavnik" }, fakeDocument).find(isReadLink);

    assert.equal(student.getAttribute("href"), `/obavestenja.html?izvodjenje=${OFFERING}`);
    assert.equal(staff.exists, false);
});
