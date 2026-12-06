// US-7.7: testovi povezivanja kartice sa GET /pocetna. Pokretanje: node --test "tests/Web/*.test.mjs"

import { test } from "node:test";
import assert from "node:assert/strict";
import { fetchHomeOverview, HOME_ENDPOINT } from "../../src/Api/wwwroot/js/home-api.js";

function fakeFetch(status, body) {
    const calls = [];
    const fetchFn = async (url, options) => {
        calls.push({ url, options });
        return {
            status,
            ok: status >= 200 && status < 300,
            json: async () => body
        };
    };
    return { fetchFn, calls };
}

test("zahtev ide na /pocetna sa tokenom samo u zaglavlju Authorization", async () => {
    const { fetchFn, calls } = fakeFetch(200, { teaching: [], enrolled: [] });

    await fetchHomeOverview("  abc123  ", fetchFn);

    assert.equal(calls.length, 1);
    assert.equal(calls[0].url, HOME_ENDPOINT);
    assert.equal(calls[0].url, "/pocetna");
    assert.equal(calls[0].options.method, "GET");
    assert.equal(calls[0].options.headers.Authorization, "Bearer abc123");
    assert.equal(calls[0].options.cache, "no-store");
    assert.doesNotMatch(calls[0].url, /token|studentId|userId/i);
});

test("vraća listu upisanih izvođenja iz odgovora", async () => {
    const enrolled = [{ offeringId: "1", courseName: "Elementi razvoja softvera", academicYear: "2026/27" }];
    const { fetchFn } = fakeFetch(200, { teaching: [], enrolled });

    const result = await fetchHomeOverview("abc", fetchFn);

    assert.equal(result.ok, true);
    assert.deepEqual(result.overview.enrolled, enrolled);
    assert.deepEqual(result.overview.teaching, []);
});

test("odgovor bez liste daje praznu listu umesto greške", async () => {
    const { fetchFn } = fakeFetch(200, {});

    const result = await fetchHomeOverview("abc", fetchFn);

    assert.equal(result.ok, true);
    assert.deepEqual(result.overview.enrolled, []);
    assert.deepEqual(result.overview.teaching, []);
});

test("odgovor koji nije ispravan JSON je neuspeh, a ne prazna lista", async () => {
    const fetchFn = async () => ({ status: 200, ok: true, json: async () => { throw new SyntaxError("bad json"); } });

    const result = await fetchHomeOverview("abc", fetchFn);

    assert.equal(result.ok, false);
    assert.equal(result.message, "Početni pregled trenutno nije dostupan.");
});

test("bez tokena se zahtev ne šalje", async () => {
    const { fetchFn, calls } = fakeFetch(200, {});

    for (const token of [undefined, null, "", "   "]) {
        const result = await fetchHomeOverview(token, fetchFn);
        assert.deepEqual(result, { ok: false, status: 401, message: "Niste prijavljeni.", isUnauthorized: true });
    }
    assert.equal(calls.length, 0);
});

test("401 sa servera znači da sesija ne važi", async () => {
    const { fetchFn } = fakeFetch(401, null);

    const result = await fetchHomeOverview("istekao", fetchFn);

    assert.equal(result.ok, false);
    assert.equal(result.isUnauthorized, true);
    assert.equal(result.message, "Sesija ne važi. Prijavite se ponovo.");
});

test("greška servera ne vraća podatke", async () => {
    const { fetchFn } = fakeFetch(500, { enrolled: [{ courseName: "ne sme da se prikaže" }] });

    const result = await fetchHomeOverview("abc", fetchFn);

    assert.equal(result.ok, false);
    assert.equal(result.status, 500);
    assert.equal(result.isUnauthorized, false);
    assert.equal("overview" in result, false);
});

test("nedostupan server daje razumljivu grešku", async () => {
    const fetchFn = async () => {
        throw new TypeError("Failed to fetch");
    };

    const result = await fetchHomeOverview("abc", fetchFn);

    assert.deepEqual(result, { ok: false, status: 0, message: "Server nije dostupan.", isUnauthorized: false });
});
