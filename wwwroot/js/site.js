
(() => {
    const savedTheme = localStorage.getItem("theme");
    const systemDark = window.matchMedia("(prefers-color-scheme: dark)").matches;

    document.documentElement.classList.toggle(
        "dark",
        savedTheme === "dark" || (!savedTheme && systemDark)
    );
})();

document.addEventListener("DOMContentLoaded", () => {

    // Dark / Light Mode
    const toggle = document.getElementById("theme-toggle");

    if (toggle) {
        function updateButton() {
            const isDark = document.documentElement.classList.contains("dark");

            toggle.textContent = isDark ? "Light Mode" : "Dark Mode";
            toggle.setAttribute("aria-pressed", String(isDark));
        }

        toggle.addEventListener("click", () => {
            const isDark = document.documentElement.classList.toggle("dark");

            localStorage.setItem("theme", isDark ? "dark" : "light");
            updateButton();
        });

        updateButton();
    }

    // Admin: confirm sensitive account actions
    document.querySelectorAll("form:has([data-confirm])").forEach(form => {
        form.addEventListener("submit", event => {
            const button = event.submitter;

            if (button?.dataset.confirm &&
                !window.confirm(button.dataset.confirm)) {
                event.preventDefault();
            }
        });
    });

    // Wallet Financial Chart Tooltip
    const chart = document.querySelector(
        'svg[aria-label="Income and expenses during the last six months"]'
    );

    if (!chart) return;

    const circles = chart.querySelectorAll("circle");

    if (circles.length === 0) return;

    const tooltip = document.createElement("div");
    tooltip.className = "wallet-chart-tooltip";
    tooltip.setAttribute("role", "tooltip");

    document.body.appendChild(tooltip);

    function positionTooltip(x, y) {
        const width = tooltip.offsetWidth;
        const height = tooltip.offsetHeight;

        const left = Math.max(
            12,
            Math.min(x + 16, window.innerWidth - width - 12)
        );

        const top = Math.max(
            12,
            Math.min(y - height - 16, window.innerHeight - height - 12)
        );

        tooltip.style.left = `${left}px`;
        tooltip.style.top = `${top}px`;
    }

    function showTooltip(circle, x, y) {
        const content = circle.dataset.tooltip;

        if (!content) return;

        tooltip.textContent = content;
        tooltip.classList.add("is-visible");

        positionTooltip(x, y);
    }

    function hideTooltip() {
        tooltip.classList.remove("is-visible");
    }

    circles.forEach(circle => {
        const title = circle.querySelector("title");

        if (!title) return;

        // Save the text, then remove the browser's white tooltip
        const tooltipText = title.textContent.replace(/\s+/g, " ").trim();

        circle.dataset.tooltip = tooltipText;
        title.remove();

        circle.setAttribute("tabindex", "0");
        circle.style.cursor = "pointer";

        circle.addEventListener("mouseenter", event => {
            showTooltip(circle, event.clientX, event.clientY);
        });

        circle.addEventListener("mousemove", event => {
            positionTooltip(event.clientX, event.clientY);
        });

        circle.addEventListener("mouseleave", hideTooltip);

        circle.addEventListener("focus", () => {
            const rect = circle.getBoundingClientRect();
            showTooltip(circle, rect.left + rect.width / 2, rect.top);
        });

        circle.addEventListener("blur", hideTooltip);
    });
});
