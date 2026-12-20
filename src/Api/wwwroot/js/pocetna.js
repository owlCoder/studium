import { fetchHomeOverview } from "./home-api.js";
import { createHomePage } from "./home-page.js";
import { attachContentLinks } from "./offering-links.js";

const TOKEN_KEY = "studium.sessionToken";

// sessionStorage vraća tekst ili ništa; ovde je rezultat uvek tekst (prazan kad tokena nema).
function readToken() {
    const value = sessionStorage.getItem(TOKEN_KEY);
    return typeof value === "string" ? value : "";
}

const tokenForm = document.getElementById("session-form");
const tokenInput = document.getElementById("session-token");

const homePage = createHomePage({
    container: document.getElementById("pocetna"),
    status: document.getElementById("home-status"),
    updated: document.getElementById("home-updated"),
    fetchOverview: token => fetchHomeOverview(token),
    tokenStore: {
        get: readToken,
        clear: () => sessionStorage.removeItem(TOKEN_KEY)
    }
});

attachContentLinks({
    container: document.getElementById("pocetna"),
    output: document.getElementById("content-result"),
    getToken: readToken,
    onUnauthorized: () => {
        sessionStorage.removeItem(TOKEN_KEY);
        homePage.load();
    }
});

tokenForm.addEventListener("submit", event => {
    event.preventDefault();
    const token = tokenInput.value.trim();
    if (token.length === 0) {
        return;
    }

    sessionStorage.setItem(TOKEN_KEY, token);
    tokenInput.value = "";
    homePage.load();
});

homePage.load();
