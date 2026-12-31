/**
 * Shared page behavior: auto-submit filters, log-level pickers, list scroll,
 * scroll-to-top, local timestamps, navigation spinner, and empty date styling.
 */
document.addEventListener("DOMContentLoaded", () => {
    bindAutoSubmit();
    bindLogLevelPickers();
    bindPageScroll();
    bindScrollToTop();
    bindLocalTimes();
    bindNavigationSpinner();
});

/**
 * Submits `data-auto-submit` forms when a control changes, and restores focus
 * to the control that caused the reload.
 */
function bindAutoSubmit(): void {                                                                                           // {NOTE} unfiled/mJ5jXhWgHpsFQ8szdfHkpD.md {EDIT} {DELETE}
    const focusParam :string = "focus";
    const autoSubmitForms : NodeListOf<HTMLFormElement> = document.querySelectorAll<HTMLFormElement>("form[data-auto-submit]");

    const urlSearchParams = new URLSearchParams(window.location.search);
    const focusId :string | null = urlSearchParams.get(focusParam);

    if (focusId) {
        const focusedElement :HTMLElement | null = document.getElementById(focusId);

        if (focusedElement instanceof HTMLElement && focusedElement.closest("form[data-auto-submit]")) {
            focusedElement.focus();

            if (focusedElement instanceof HTMLInputElement &&
                (focusedElement.type === "search" || focusedElement.type === "text")) {
                requestAnimationFrame(() => focusedElement.select());
            }
        }

        urlSearchParams.delete(focusParam);
        const query = urlSearchParams.toString();
        history.replaceState(null, "", window.location.pathname + (query ? `?${query}` : "") + window.location.hash);
    }

    autoSubmitForms.forEach((form) => {
        form.addEventListener("submit", (event: SubmitEvent) => {
            const search = form.querySelector<HTMLInputElement>("input[type='search']");
            const submitter = event.submitter;

            if (search?.id && submitter instanceof HTMLButtonElement && submitter.type === "submit") {
                let input :HTMLInputElement | null = form.querySelector<HTMLInputElement>(`input[name="${focusParam}"]`);

                if (!input) {
                    input = document.createElement("input");
                    input.type = "hidden";
                    input.name = focusParam;
                    form.appendChild(input);
                }

                input.value = search.id;
            }
        });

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

                scheduleNavigationSpinner();
                form.submit();
            });
        });
    });
}

/**
 * Updates each log-level picker button and menu when a level is chosen.
 */
function bindLogLevelPickers(): void {
    document.querySelectorAll<HTMLButtonElement>(".log-level-picker").forEach((button) => {
        const menu = button.parentElement?.querySelector<HTMLElement>(".log-level-menu");

        if (!menu) {
            return;
        }

        menu.querySelectorAll<HTMLInputElement>("input[type='radio']").forEach((radio) => {
            radio.addEventListener("change", () => {
                const badge = radio.parentElement?.querySelector(".log-level");

                if (badge) {
                    button.replaceChildren(badge.cloneNode(true));
                }

                menu.querySelectorAll<HTMLElement>(".dropdown-item").forEach((item) => {
                    const input = item.querySelector<HTMLInputElement>("input[type='radio']");
                    item.setAttribute("aria-current", input?.checked ? "true" : "false");
                });
            });
        });
    });
}

/**
 * Restores `#page-container` scroll from the query string and copies the
 * current offset into `data-scroll-input` fields on submit.
 */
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

/**
 * Shows the scroll-to-top button after the list scrolls past a threshold and
 * returns the container to the top when the button is clicked.
 */
function bindScrollToTop(): void {                                                                                          // {NOTE} unfiled/oAVMtg9WXPzeYcBjNBANys.md {EDIT} {DELETE}
    const container = document.getElementById("page-container");
    const button = document.getElementById("scroll-to-top");

    if (!(container instanceof HTMLElement) || !(button instanceof HTMLButtonElement)) {
        return;
    }

    const threshold = 80;
    const prefersReducedMotion :boolean = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    /**
     * Shows or hides the scroll-to-top button from the current scroll offset.
     */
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

/**
 * Shows a delayed spinner for in-page link clicks and form submits, and hides
 * it when the page is restored from the back-forward cache.
 */
function bindNavigationSpinner(): void {
    document.addEventListener("click", (event) => {
        if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
            return;
        }

        const target = event.target;

        if (!(target instanceof Element)) {
            return;
        }

        const link = target.closest("a");

        if (!(link instanceof HTMLAnchorElement) || !navigatesCurrentPage(link)) {
            return;
        }

        scheduleNavigationSpinner();
    });

    document.addEventListener("submit", (event) => {
        const form = event.target;

        if (!(form instanceof HTMLFormElement) || event.defaultPrevented || (form.target !== "" && form.target !== "_self")) {
            return;
        }

        scheduleNavigationSpinner();
    });

    window.addEventListener("pagehide", () => {
        window.clearTimeout(navigationSpinnerTimer);
    });

    window.addEventListener("pageshow", (event) => {
        if (event.persisted) {
            hideNavigationSpinner();
        }
    });
}

/**
 * Reports whether a link navigates the current page.
 * @param link Anchor that was clicked.
 * @returns `true` when the click should show the navigation spinner.
 */
function navigatesCurrentPage(link: HTMLAnchorElement): boolean {
    if (link.hasAttribute("download") || (link.target !== "" && link.target !== "_self")) {
        return false;
    }

    let url: URL;

    try {
        url = new URL(link.href);
    } catch {
        return false;
    }

    if (url.origin !== window.location.origin) {
        return false;
    }

    const sameDocument = url.pathname === window.location.pathname && url.search === window.location.search;
    const handler = url.searchParams.get("handler");

    if (sameDocument && url.hash !== window.location.hash) {
        return false;
    }

    if (handler !== null && handler.toLowerCase().startsWith("download")) {
        return false;
    }

    return true;
}

/** Delay before the navigation spinner appears, in milliseconds. */
const navigationSpinnerDelayMs = 300;
/** Timer id for the pending navigation spinner. */
let navigationSpinnerTimer = 0;

/**
 * Starts the navigation spinner after {@link navigationSpinnerDelayMs}.
 */
function scheduleNavigationSpinner(): void {
    window.clearTimeout(navigationSpinnerTimer);
    navigationSpinnerTimer = window.setTimeout(showNavigationSpinner, navigationSpinnerDelayMs);
}

/**
 * Reveals the navigation spinner when it is present on the page.
 */
function showNavigationSpinner(): void {
    const spinner = document.getElementById("nav-spinner");

    if (spinner instanceof HTMLElement) {
        spinner.hidden = false;
    }
}

/**
 * Cancels a pending spinner and hides it when it is visible.
 */
function hideNavigationSpinner(): void {
    window.clearTimeout(navigationSpinnerTimer);
    const spinner = document.getElementById("nav-spinner");

    if (spinner instanceof HTMLElement) {
        spinner.hidden = true;
    }
}

/**
 * Rewrites `time.local-time` stamps into the browser's local time zone.
 */
function bindLocalTimes(): void {
    document.querySelectorAll<HTMLTimeElement>("time.local-time").forEach((stamp) => {
        const instant = new Date(stamp.dateTime);

        if (Number.isNaN(instant.getTime())) {
            return;
        }

        stamp.textContent = stamp.dataset.timeFormat === "seconds"
            ? formatLocalSeconds(instant)
            : formatLocalMilliseconds(instant);
    });
}

/**
 * Formats a timestamp with a 12-hour clock and milliseconds.
 * @param instant Date to format.
 * @returns Local timestamp text.
 */
function formatLocalMilliseconds(instant: Date): string {
    const hours24 = instant.getHours();
    const hours12 = hours24 % 12 || 12;
    const meridiem = hours24 < 12 ? "AM" : "PM";

    return `${instant.getFullYear()}-${padTime(instant.getMonth() + 1)}-${padTime(instant.getDate())} ${padTime(hours12)}:${padTime(instant.getMinutes())}:${padTime(instant.getSeconds())}.${padTime(instant.getMilliseconds(), 3)} ${meridiem}`;
}

/**
 * Formats a timestamp with a 24-hour clock and seconds.
 * @param instant Date to format.
 * @returns Local timestamp text.
 */
function formatLocalSeconds(instant: Date): string {
    return `${instant.getFullYear()}-${padTime(instant.getMonth() + 1)}-${padTime(instant.getDate())} ${padTime(instant.getHours())}:${padTime(instant.getMinutes())}:${padTime(instant.getSeconds())}`;
}

/**
 * Pads a time component with leading zeros.
 * @param value Number to pad.
 * @param width Minimum digit count. Defaults to 2.
 * @returns Zero-padded text.
 */
function padTime(value: number, width: number = 2): string {
    return String(value).padStart(width, "0");
}

document.addEventListener("change", (event) => {
    const target = event.target;

    if (target instanceof HTMLInputElement && target.type === "date") {
        target.classList.toggle("is-empty", target.value === "");
    }
});
