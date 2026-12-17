import assert from "node:assert/strict";
import { test } from "node:test";
import { setImmediate } from "node:timers/promises";
import { FakeElement } from "./fake-dom.mjs";
import { formatLocalDateTime } from "../../src/Api/wwwroot/js/date-format.js";

const offeringId = "33333333-0000-0000-0000-000000000001";
const assignmentId = "66666666-0000-0000-0000-000000000001";
const editedAt = "2026-12-17T10:00:05Z";
const assignment = {
    id: assignmentId,
    title: "Zadatak",
    description: "Novi opis",
    instructions: "Uputstvo",
    deadline: "2026-12-20T12:00:00Z",
    status: "Published"
};

for (const { name, details, edited, showMarker } of [
    { name: "izmenjen opis u detaljima", details: true, edited: true, showMarker: true },
    { name: "neizmenjen opis u detaljima", details: true, edited: false, showMarker: false },
    { name: "izmenjen opis u listi", details: false, edited: true, showMarker: false }
]) {
    test(name, async t => {
        const output = new FakeElement("div");
        const status = new FakeElement("p");
        const search = `?izvodjenje=${offeringId}${details ? `&zadatak=${assignmentId}` : ""}`;
        const response = { ...assignment, descriptionEditedAt: edited ? editedAt : null };
        const globals = {
            window: { location: { search } },
            document: {
                getElementById: id => id === "assignments" ? output : status,
                createElement: tag => Object.assign(new FakeElement(tag), { style: {} })
            },
            sessionStorage: { getItem: () => "test-session" },
            fetch: async () => ({ ok: true, json: async () => details ? response : [response] })
        };

        for (const [key, value] of Object.entries(globals)) {
            const original = Object.getOwnPropertyDescriptor(globalThis, key);
            Object.defineProperty(globalThis, key, { value, configurable: true, writable: true });
            t.after(() => original
                ? Object.defineProperty(globalThis, key, original)
                : Reflect.deleteProperty(globalThis, key));
        }

        await import(`../../src/Api/wwwroot/js/student-assignments.js?${encodeURIComponent(name)}`);
        await setImmediate();

        assert.equal(status.textContent, "");
        assert.ok(output.find(node => node.tagName === "ARTICLE"));
        const timestamp = output.find(node => node.tagName === "TIME");
        assert.equal(Boolean(timestamp), showMarker);
        if (showMarker) {
            assert.equal(timestamp.dateTime, editedAt);
            assert.equal(timestamp.textContent, formatLocalDateTime(editedAt, true));
        }
    });
}
