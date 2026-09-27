document.addEventListener("DOMContentLoaded", () => {
    bindAutoSubmit();
    bindPageScroll();
    bindScrollToTop();
});

function bindAutoSubmit(): void {                                                                                           // {NOTE} unfiled/mJ5jXhWgHpsFQ8szdfHkpD.md {EDIT} {DELETE}
    const focusParam :string = "focus";
    const autoSubmitForms : NodeListOf<HTMLFormElement> = document.querySelectorAll<HTMLFormElement>("form[data-auto-submit]");

    const urlSearchParams = new URLSearchParams(window.location.search);
    const focusId :string | null = urlSearchParams.get(focusParam);

    if (focusId) {
        const focusedElement :HTMLElement | null = document.getElementById(focusId);

        if (focusedElement instanceof HTMLElement && focusedElement.closest("form[data-auto-submit]")) {
            focusedElement.focus();
        }

        urlSearchParams.delete(focusParam);
        const query = urlSearchParams.toString();
        history.replaceState(null, "", window.location.pathname + (query ? `?${query}` : "") + window.location.hash);
    }

    autoSubmitForms.forEach((form) => {
        form.querySelectorAll<HTMLInputElement | HTMLSelectElement>("input, select").forEach((control) => {
            control.addEventListener("change", () => {
                if (control.id) {
                    let input :HTMLInputElement | null = form.querySelector<HTMLInputElement>(`input[name="${focusParam}"]`);

                    if (!input) {
                        input = document.createElement("input");
                        input.type = "hidden";
                        input.name = focusParam;
                        form.appendChild(input);
                    }

                    input.value = control.id;
                }

                form.submit();
            });
        });
    });
}

function bindPageScroll(): void {                                                                                           // {NOTE} unfiled/mEwP39LaoB381BQPWS56QA.md {EDIT} {DELETE}
    const container = document.getElementById("page-container");

    if (!(container instanceof HTMLElement)) {
        return;
    }

    // Posts that redirect back to a list carry the offset in the query string,
    // and hidden inputs marked data-scroll-input supply it on submit.
    const requestedScroll :number = Number(new URLSearchParams(window.location.search).get("scroll"));

    if (Number.isFinite(requestedScroll) && requestedScroll > 0) {
        container.scrollTop = requestedScroll;
    }

    document.querySelectorAll<HTMLInputElement>("input[data-scroll-input]").forEach((input) => {
        input.form?.addEventListener("submit", () => {
            input.value = String(Math.round(container.scrollTop));
        });
    });
}

function bindScrollToTop(): void {                                                                                          // {NOTE} unfiled/oAVMtg9WXPzeYcBjNBANys.md {EDIT} {DELETE}
    const container = document.getElementById("page-container");
    const button = document.getElementById("scroll-to-top");

    if (!(container instanceof HTMLElement) || !(button instanceof HTMLButtonElement)) {
        return;
    }

    const threshold = 80;
    const prefersReducedMotion :boolean = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    const updateVisibility = () => {

        if (container.scrollTop > threshold) {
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

    container.addEventListener("scroll", updateVisibility, { passive: true });                                              // {NOTE} unfiled/g65o4zypXsoVBEG2kFtxWb.md {EDIT} {DELETE}
    updateVisibility();

    button.addEventListener("click", () => {
        container.scrollTo({
            top: 0,
            behavior: prefersReducedMotion ? "auto" : "smooth",
        });
    });
}
