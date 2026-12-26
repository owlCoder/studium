// US-8.7: klijent obaveštenja. Pokretanje: node --test "tests/Web/*.test.mjs"
import { test } from "node:test";
import assert from "node:assert/strict";
import { createAnnouncementApi } from "../../src/Api/wwwroot/js/announcement-api.js";

// Lažni server: pamti zahtjeve i uvijek vraća isti odgovor.
function fakeFetch(status, body) {
    const calls = [];
    const fetchFn = (url, options) => {
        calls.push(`${options.method} ${url}`);
        return Promise.resolve({ ok: status < 300, status, json: () => Promise.resolve(body) });
    };
    return { calls, fetchFn };
}

test("novi nacrt ide POST-om, postojeći PUT-om, objava i povlačenje na svoje adrese", async () => {
    const { calls, fetchFn } = fakeFetch(201, { id: "a1" });
    const api = createAnnouncementApi("tok", fetchFn);

    const created = await api.saveDraft("of1", "", "Naslov", "Tekst");
    await api.saveDraft("of1", "a1", "Naslov", "Tekst");
    await api.publish("a1");
    await api.withdraw("a1");

    assert.equal(created.id, "a1");
    assert.deepEqual(calls, ["POST /api/izvodjenja/of1/obavestenja", "PUT /api/obavestenja/a1",
        "POST /api/obavestenja/a1/objava", "POST /api/obavestenja/a1/povlacenje"]);
});

test("greška servera i nedostupan server vraćaju objekat, bez izuzetka", async () => {
    const failed = await createAnnouncementApi("tok", fakeFetch(400, { error: "TitleRequired" }).fetchFn).publish("a1");
    const offline = await createAnnouncementApi("tok", () => Promise.reject(new TypeError("mreža"))).publish("a1");

    assert.deepEqual(failed, { ok: false, status: 400, error: "TitleRequired", id: "" });
    assert.deepEqual(offline, { ok: false, status: 0, error: "", id: "" });
});