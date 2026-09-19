document.addEventListener("DOMContentLoaded", () => {
    const forms = document.querySelectorAll<HTMLFormElement>("form[data-auto-submit]");

    forms.forEach((form) => {
        form.querySelectorAll<HTMLInputElement | HTMLSelectElement>("input, select").forEach((control) => {
            control.addEventListener("change", () => form.submit());
        });
    });

    const container = document.getElementById("page-container");
    if (!(container instanceof HTMLElement)) {
        return;
    }

    // Posts that redirect back to a list carry the offset in the query string,
    // and hidden inputs marked data-scroll-input supply it on submit.
    const requestedScroll = Number(new URLSearchParams(window.location.search).get("scroll"));
    if (Number.isFinite(requestedScroll) && requestedScroll > 0) {
        container.scrollTop = requestedScroll;
    }

    document.querySelectorAll<HTMLInputElement>("input[data-scroll-input]").forEach((input) => {
        input.form?.addEventListener("submit", () => {
            input.value = String(Math.round(container.scrollTop));
        });
    });

    const button = document.getElementById("scroll-to-top");
    if (!(button instanceof HTMLButtonElement)) {
        return;
    }

    const threshold = 80;
    const prefersReducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    const updateVisibility = () => {
        const show = container.scrollTop > threshold;
        if (show) {
            button.hidden = false;
            requestAnimationFrame(() => button.classList.add("is-visible"));
            return;
        }

        button.classList.remove("is-visible");
        if (prefersReducedMotion) {
            button.hidden = true;
        }
    };

    button.addEventListener("transitionend", (event) => {
        if (event.propertyName === "opacity" && !button.classList.contains("is-visible")) {
            button.hidden = true;
        }
    });

    container.addEventListener("scroll", updateVisibility, { passive: true });
    updateVisibility();

    button.addEventListener("click", () => {
        container.scrollTo({
            top: 0,
            behavior: prefersReducedMotion ? "auto" : "smooth",
        });
    });
});
