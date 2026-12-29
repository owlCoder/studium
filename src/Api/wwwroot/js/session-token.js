// US-7.7: token sesije u sessionStorage, zajednički za početnu stranu i formu obaveštenja (US-8.7).
export const TOKEN_KEY = "studium.sessionToken";

// sessionStorage vraća tekst ili ništa; ovde je rezultat uvek tekst (prazan kad tokena nema).
export function readToken() {
    const value = sessionStorage.getItem(TOKEN_KEY);
    return typeof value === "string" ? value : "";
}
