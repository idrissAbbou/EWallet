document.addEventListener("DOMContentLoaded", () => {
    const form = document.getElementById("account-filters");
    const search = document.getElementById("search");
    const sort = document.getElementById("sort");

    if (!form || !search || !sort) return;

    let timer;

    search.addEventListener("input", () => {
        clearTimeout(timer);
        timer = setTimeout(() => form.requestSubmit(), 500);
    });

    sort.addEventListener("change", () => {
        clearTimeout(timer);
        form.requestSubmit();
    });
});