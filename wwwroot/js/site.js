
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

    // Transfer recipient verification
    const verifyButton = document.getElementById("verify-recipient");

    if (verifyButton) {
        const form = verifyButton.closest("form");
        const accountInput = document.getElementById("NumeroCompteDestinataire");
        const recipientResult = document.getElementById("recipient-result");
        const recipientName = document.getElementById("recipient-name");
        const recipientError = document.getElementById("recipient-error");
        const reviewButton = document.getElementById("review-transfer");

        let verifiedAccount = null;

        function resetRecipient() {
            verifiedAccount = null;
            recipientResult.classList.add("hidden");
            recipientError.classList.add("hidden");
            recipientName.textContent = "";
            reviewButton.disabled = true;
        }

        resetRecipient();

        accountInput.addEventListener("input", resetRecipient);

        verifyButton.addEventListener("click", async () => {
            resetRecipient();

            const accountNumber = accountInput.value.trim();

            if (!accountNumber) {
                recipientError.textContent = "Enter a recipient account number.";
                recipientError.classList.remove("hidden");
                return;
            }

            verifyButton.disabled = true;
            verifyButton.textContent = "Verifying...";

            try {
                const data = new FormData();
                data.append("accountNumber", accountNumber);
                data.append(
                    "__RequestVerificationToken",
                    form.querySelector('[name="__RequestVerificationToken"]').value
                );

                const response = await fetch(verifyButton.dataset.url, {
                    method: "POST",
                    body: data
                });

                const result = await response.json();

                if (accountInput.value.trim() !== accountNumber)
                    return;

                if (!response.ok) {
                    recipientError.textContent =
                        result.message || "Unable to verify recipient.";
                    recipientError.classList.remove("hidden");
                    return;
                }

                verifiedAccount = accountNumber;
                recipientName.textContent = result.recipientName;
                recipientResult.classList.remove("hidden");
                reviewButton.disabled = false;
            } catch {
                recipientError.textContent =
                    "Unable to verify recipient. Please try again.";
                recipientError.classList.remove("hidden");
            } finally {
                verifyButton.disabled = false;
                verifyButton.textContent = "Verify";
            }
        });

        form.addEventListener("submit", event => {
            if (!verifiedAccount ||
                verifiedAccount !== accountInput.value.trim()) {
                event.preventDefault();
            }
        });
    }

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
            Math.min(y - height - 16, window.innerHeight - 12)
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
