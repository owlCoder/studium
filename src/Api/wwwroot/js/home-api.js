// US-7.7: klijent za GET /pocetna (US-7.4).
//
// Token sesije ide samo u zaglavlje Authorization, kako zahteva US-7.5.
// ID studenta se nikad ne šalje: server ga uzima iz sesije.

export const HOME_ENDPOINT = "/pocetna";

// Zamjena za odgovor kada server nije dostupan (fetch odbije obećanje).
const UNREACHABLE = Object.freeze({ status: 0, ok: false });

// Klasu koristi offering-links.js (US-7.10).
export class HomeApiError extends Error {
    /**
     * @param {string} message
     * @param {number} status HTTP status odgovora (0 ako odgovora nije bilo)
     */
    constructor(message, status) {
        super(message);
        this.name = "HomeApiError";
        this.status = status;
    }

    get isUnauthorized() {
        return this.status === 401;
    }
}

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

    // fetch odbija obećanje kada server nije dostupan; to se pretvara u ishod, ne u izuzetak.
    const response = await fetchFn(HOME_ENDPOINT, {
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

    if (!response.ok) {
        return failure(response.status, "Početni pregled trenutno nije dostupan.");
    }

    // Odgovor koji nije ispravan JSON je greška servera, a ne prazna lista (US-7.11).
    const overview = await response.json().catch(() => undefined);

    if (overview === undefined) {
        return failure(response.status, "Početni pregled trenutno nije dostupan.");
    }

    return {
        ok: true,
        overview: {
            teaching: Array.isArray(overview?.teaching) ? overview.teaching : [],
            enrolled: Array.isArray(overview?.enrolled) ? overview.enrolled : []
        }
    };
}

function failure(status, message) {
    return { ok: false, status, message, isUnauthorized: status === 401 };
}
