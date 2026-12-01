
document.addEventListener("DOMContentLoaded", () => {
    const form = document.getElementById("account-filters");
    const search = document.getElementById("search");
    const sort = document.getElementById("sort");
    const results = document.getElementById("accounts-results");

    if (!form || !search || !sort || !results) return;

    let timer;
    let controller;

    async function loadAccounts(url, updateHistory = true) {
        controller?.abort();
        controller = new AbortController();
        const signal = controller.signal;

        try {
            const response = await fetch(url, {
                signal,
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });

            if (!response.ok) {
                throw new Error("Unable to load accounts.");
            }

            const html = await response.text();
            const documentResult = new DOMParser().parseFromString(
                html,
                "text/html"
            );

            const newResults = documentResult.getElementById("accounts-results");

            if (!newResults) {
                throw new Error("Accounts results not found.");
            }

            results.innerHTML = newResults.innerHTML;

            if (updateHistory) {
                history.replaceState(null, "", url);
            }
        } catch (error) {
            if (error.name !== "AbortError") {
                console.error("Account search failed:", error);
            }
        }
    }

    function applyFilters() {
        const url = new URL(form.action, window.location.origin);

        url.searchParams.set("search", search.value);
        url.searchParams.set("sort", sort.value);

        loadAccounts(url.toString());
    }

    search.addEventListener("input", () => {
        clearTimeout(timer);
        controller?.abort();

        timer = setTimeout(applyFilters, 300);
    });

    sort.addEventListener("change", () => {
        clearTimeout(timer);
        applyFilters();
    });

    form.addEventListener("submit", (event) => {
        event.preventDefault();
        clearTimeout(timer);
        applyFilters();
    });

    results.addEventListener("click", (event) => {
        const link = event.target.closest("a[href]");

        if (!link || !link.closest('nav[aria-label="Accounts pagination"]')) {
            return;
        }

        event.preventDefault();
        clearTimeout(timer);

        const url = new URL(link.href);
        url.searchParams.set("search", search.value);
        url.searchParams.set("sort", sort.value);

        loadAccounts(url.toString());
    });
});
