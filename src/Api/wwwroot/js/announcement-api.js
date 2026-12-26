// US-8.7: klijent za čuvanje nacrta (US-8.2, US-8.5), objavu i povlačenje (US-8.3).
// Token sesije ide samo u zaglavlje; autora server uzima iz sesije. Ne baca izuzetke.

// Zamjena za odgovor kada server nije dostupan.
const UNREACHABLE = Object.freeze({ ok: false, status: 0 });

// Zamjena za odgovor bez tijela (204) ili sa tijelom koje nije JSON.
const NO_BODY = Object.freeze({});

/**
 * @param {string} token token sesije iz US-7.5
 * @param {typeof fetch} fetchFn zamjenjiv u testovima
 */
export function createAnnouncementApi(token, fetchFn = globalThis.fetch) {
    async function send(method, url, payload) {
        const response = await fetchFn(url, {
            method,
            headers: {
                Accept: "application/json",
                "Content-Type": "application/json",
                Authorization: `Bearer ${token}`
            },
            body: JSON.stringify(payload)
        }).then(result => result, () => UNREACHABLE);

        const body = response === UNREACHABLE
            ? NO_BODY
            : await response.json().then(data => Object(data), () => NO_BODY);

        return { ok: response.ok, status: response.status, error: text(body.error), id: text(body.id) };
    }

    return {
        // Prvo čuvanje pravi nacrt (POST), svako sljedeće mijenja isti nacrt.
        saveDraft: (offeringId, id, title, body) => id.length === 0
            ? send("POST", `/api/izvodjenja/${offeringId}/obavestenja`, { title, body })
            : send("PUT", `/api/obavestenja/${id}`, { title, body }),
        publish: id => send("POST", `/api/obavestenja/${id}/objava`, NO_BODY),
        withdraw: id => send("POST", `/api/obavestenja/${id}/povlacenje`, NO_BODY)
    };
}

function text(value) {
    return typeof value === "string" ? value : "";
}
