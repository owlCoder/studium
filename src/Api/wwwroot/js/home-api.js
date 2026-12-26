// US-7.7: klijent za GET /pocetna (US-7.4).
//
// Token sesije ide samo u zaglavlje Authorization, kako zahteva US-7.5.
// ID studenta se nikad ne šalje: server ga uzima iz sesije.

export const HOME_ENDPOINT = "/pocetna";

// Zamjena za odgovor kada server nije dostupan (fetch odbije obećanje).
const UNREACHABLE = Object.freeze({ status: 0, ok: false });

// Zamjena za tijelo odgovora koje nije ispravan JSON.
const INVALID_JSON = Object.freeze({});

/**
 * Učitava početni pregled prijavljenog korisnika. Ne baca izuzetke: svaki ishod
 * vraca kao objekat, pa pozivalac provjerava polje ok.
 *
 * @param {string} sessionToken token sesije iz US-7.5
 * @param {typeof fetch} fetchFn zamenjiv u testovima
 * @returns {Promise<{ ok: true, overview: { teaching: object[], enrolled: object[] } } |
 * { ok: false, status: number, message: string, isUnauthorized: boolean } >}
 */
export async function fetchHomeOverview(sessionToken, fetchFn = globalThis.fetch) {
    if (typeof sessionToken !== "string" || sessionToken.trim().length === 0) {
        return failure(401, "Niste prijavljeni.");
    }

    // fetch odbija obećanje kada server nije dostupan; drugi argument then-a to pretvara u ishod, ne u izuzetak.
    const response = await fetchFn(HOME_ENDPOINT, {
        method: "GET",
        headers: {
            Accept: "application/json",
            Authorization: `Bearer ${sessionToken.trim()}`
        },
        cache: "no-store"
    }).then(result => result, () => UNREACHABLE);

    if (response === UNREACHABLE) {
        return failure(0, "Server nije dostupan.");
    }

    if (response.status === 401) {
        return failure(401, "Sesija ne važi. Prijavite se ponovo.");
    }

    if (!response.ok) {
        return failure(response.status, "Početni pregled trenutno nije dostupan.");
    }

    // Odgovor koji nije ispravan JSON je greška servera, a ne prazna lista (US-7.11).
    const overview = await response.json().then(body => body, () => INVALID_JSON);

    if (overview === INVALID_JSON) {
        return failure(response.status, "Početni pregled trenutno nije dostupan.");
    }

    return {
        ok: true,
        overview: {
            teaching: listOf(overview, "teaching"),
            enrolled: listOf(overview, "enrolled")
        }
    };
}

// Object(...) od bilo koje vrijednosti pravi objekat, pa se polje čita bez provjere praznih vrijednosti.
function listOf(body, name) {
    const value = Object(body)[name];
    return Array.isArray(value) ? value : [];
}

function failure(status, message) {
    return { ok: false, status, message, isUnauthorized: status === 401 };
}
