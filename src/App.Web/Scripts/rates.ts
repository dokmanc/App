/**
 * Rates list and dialog behavior: amount filtering and padding, plus the edit
 * and delete modals that load current values and post through fetch.
 */
import { parse, valid } from "./unobtrusive-validation.js";
import "./rate-validation.js";

/**
 * Reports whether an event target is the rate amount input.
 * @param target Event target to inspect.
 * @returns `true` when the target is an amount `HTMLInputElement`.
 */
const fnIsAmount = (target: EventTarget | null): target is HTMLInputElement =>
    target instanceof HTMLInputElement && target.dataset.rateField === "amount";                                        // {NOTE} unfiled/bBTM9RxscQSn35fB1gizSk.md {EDIT} {DELETE}

// Amount stays a text field so 12.50 can remain on screen. Inserts may keep a
// leading minus, digits, and at most two digits after the decimal.
document.addEventListener("beforeinput", (event) => {
    if (!fnIsAmount(event.target)) {
        return;
    }

    if (!event.data) {
        return;
    }

    const start = event.target.selectionStart ?? event.target.value.length;
    const end = event.target.selectionEnd ?? event.target.value.length;
    const next = event.target.value.slice(0, start) + event.data + event.target.value.slice(end);

    if (!/^-?\d*(?:\.\d{0,2})?$/.test(next)) {                                                                          // {NOTE} unfiled/bHf7HgMCaCJFCqhTbRcogp.md {EDIT} {DELETE}
        event.preventDefault();
    }
});

/**
 * Pads a numeric amount to two decimal places.
 * @param text Amount text to format.
 * @returns Padded amount, or `null` when the text is not a valid amount.
 */
const fnTwoDecimalAmount = (text: string): string | null => {
    const match = /^(-?)(\d+)(?:\.(\d{0,2}))?$/.exec(text.trim());

    if (!match) {
        return null;
    }

    const digits = match[3] ?? "";
    const fraction = digits + (digits.length === 1 ? "0" : digits.length === 0 ? "00" : "");

    return `${match[1]}${match[2]}.${fraction}`;
};

/**
 * Writes a two-decimal amount into the field when the current text can be padded.
 * @param amount Amount input to format.
 */
const fnApplyAmountFormat = (amount: HTMLInputElement): void => {
    const formatted = fnTwoDecimalAmount(amount.value);

    if (formatted === null) {
        return;
    }

    amount.value = formatted;
};

/**
 * Pads every amount field under a root node.
 * @param root Document or element that contains the amount inputs.
 */
const fnFormatAmounts = (root: ParentNode): void => {
    root.querySelectorAll<HTMLInputElement>("[data-rate-field='amount']").forEach(fnApplyAmountFormat);
};

document.addEventListener("focusout", (event) => {
    if (!fnIsAmount(event.target)) {
        return;
    }

    fnApplyAmountFormat(event.target);
});

document.addEventListener("DOMContentLoaded", () => {

    const editModal = document.getElementById("rate-modal");
    const deleteModal = document.getElementById("rate-delete-modal");
    const pageContainer = document.getElementById("page-container");

    /**
     * Reads the element that opened a Bootstrap modal.
     * @param event Modal event that may carry `relatedTarget`.
     * @returns Trigger element, or `null` when the server reopened the dialog.
     */
    const fnTrigger = (event: Event): HTMLElement | null => {
        if (!('relatedTarget' in event)) return null;
        const related = event.relatedTarget;
        return related instanceof HTMLElement ? related : null;
    };

    /**
     * Reads the list container's current scroll offset.
     * @returns Rounded `scrollTop` as a string, or `"0"` when the container is missing.
     */
    const fnScrollOffset = (): string => String(Math.round(pageContainer?.scrollTop ?? 0));

    /**
     * Settings that distinguish the edit dialog from the delete dialog.
     */
    interface DialogOptions {
        /** Modal root element. */
        modal: HTMLElement;
        /** Wrapper the server re-renders, swapped as a unit. */
        bodySelector: string;
        /** Message shown when the row is no longer there. */
        missingMessage: string;
        /** Extra work once new markup is in place, such as rebuilding validation. */
        afterSwap?: () => void;
    }

    /**
     * Both dialogs work the same way: they read current values from the server
     * when they open, swap that markup in, and post through fetch so a refused
     * write can redisplay without the dialog closing.
     * @param options Dialog-specific selectors, messages, and post-swap work.
     * @returns Load, field lookup, and action-button sync helpers for the dialog.
     */
    const fnCreateDialog = (options: DialogOptions) => {

        const modal = options.modal;
        const form = modal.querySelector("form");
        const body = modal.querySelector(".modal-body");
        const action = modal.querySelector<HTMLButtonElement>('button[type="submit"]');
        const url = modal.dataset.rateFormUrl ?? window.location.pathname;

        let pending = false;

        /**
         * Finds a named field inside this dialog.
         * @param name Value of `data-rate-field` or `data-rate-delete-field`.
         * @returns Matching input, or `null` when none exists.
         */
        const fnField = (name: string): HTMLInputElement | null =>
            modal.querySelector<HTMLInputElement>(`[data-rate-field="${name}"], [data-rate-delete-field="${name}"]`);

        // A row that is gone cannot be written, so the button follows the markup.
        /**
         * Enables or disables the dialog submit button from the current markup.
         */
        const fnSyncAction = (): void => {

            if (!action) {
                return;
            }

            const rendered = modal.querySelector(options.bodySelector);
            action.disabled = rendered instanceof HTMLElement
                ? rendered.dataset.rateMissing === "true"
                : true;
        };

        /**
         * Replaces the dialog body with matching markup from a server response.
         * @param html Response HTML that contains the replacement wrapper.
         * @param selector Selector for the wrapper to swap in.
         * @returns `true` when the body was replaced.
         */
        const fnSwap = (html: string, selector: string): boolean => {

            const parsed = new DOMParser().parseFromString(html, "text/html");
            const replacement = parsed.querySelector(selector);

            if (!replacement || !body) {
                return false;
            }

            body.innerHTML = replacement.outerHTML;
            fnSyncAction();
            options.afterSwap?.();
            return true;
        };

        /**
         * Shows an error in the dialog body and disables submit.
         * @param message Error text to display.
         */
        const fnShowMessage = (message: string): void => {

            if (body) {
                body.innerHTML =
                    `<div class="alert alert-danger mb-0" role="alert">${message}</div>`;
            }

            if (action) {
                action.disabled = true;
            }
        };

        // Current values come from the database, never from the table row, so a
        // stale list cannot seed the dialog.
        /**
         * Fetches current dialog markup for a rate, or for a new rate when both
         * keys are empty.
         * @param name Rate name, or an empty string for a new rate.
         * @param effective Effective date, or an empty string for a new rate.
         */
        const fnLoad = (name: string, effective: string): void => {

            if (body) {
                body.innerHTML = `
                    <div class="d-flex align-items-center gap-2 text-muted" role="status">
                        <span class="spinner-border spinner-border-sm" aria-hidden="true"></span>
                        <span>Loading the current values...</span>
                    </div>`;
            }

            if (action) {
                action.disabled = true;
            }

            // The list filter and offset ride along so the swapped hidden
            // inputs post back the view the user is looking at.
            const target = new URL(url, window.location.origin);
            const search = new URL(window.location.href).searchParams.get("search");

            if (search) {
                target.searchParams.set("search", search);
            }

            target.searchParams.set("scroll", fnScrollOffset());

            if (name && effective) {
                target.searchParams.set("name", name);
                target.searchParams.set("effectiveDate", effective);
            }

            fetch(target.pathname + target.search)
                .then((response) => {
                    if (response.status === 404) {
                        fnShowMessage(options.missingMessage);
                        return null;
                    }

                    if (!response.ok) {
                        fnShowMessage("The rate could not be loaded. See the Logs page for details.");
                        return null;
                    }

                    return response.text();
                })
                .then((html) => {
                    if (html !== null && !fnSwap(html, options.bodySelector)) {
                        fnShowMessage("The rate could not be loaded. See the Logs page for details.");
                    }
                })
                .catch(() => {
                    fnShowMessage("The rate could not be loaded. See the Logs page for details.");
                });
        };

        /**
         * Reloads the open dialog from the original or current rate keys.
         */
        const fnReload = (): void => fnLoad(
            fnField("original-name")?.value ?? fnField("name")?.value ?? "",
            fnField("original-effective")?.value ?? fnField("effective")?.value ?? "");

        // The reload link works on its own without scripting, so it is only
        // hijacked here, where it can refill the open dialog.
        modal.addEventListener("click", (event) => {

            const target = event.target;

            if (!(target instanceof Element) || !target.closest("[data-rate-reload]")) {
                return;
            }

            event.preventDefault();
            fnReload();
        });

        if (form instanceof HTMLFormElement) {

            /**
             * Builds the list URL that keeps the current filter and scroll offset.
             * @returns Path and query string for the list the user is viewing.
             */
            const fnListUrl = (): string => {
                const current = new URL(window.location.href);
                current.searchParams.set("scroll", fnScrollOffset());
                return current.pathname + current.search;
            };

            form.addEventListener("submit", (event) => {

                if (!valid(form)) {
                    event.preventDefault();
                    return;
                }

                event.preventDefault();

                if (pending) {
                    return;
                }

                const scrollInput = form.querySelector<HTMLInputElement>("input[data-scroll-input]");

                if (scrollInput) {
                    scrollInput.value = fnScrollOffset();
                }

                pending = true;

                if (action) {
                    action.disabled = true;
                }

                // redirect: "manual" keeps fetch from consuming the redirected
                // GET, which would swallow the TempData status message.
                fetch(form.action, { method: "POST", body: new FormData(form), redirect: "manual" })
                    .then((response) => {
                        if (response.type === "opaqueredirect" || response.status === 0) {
                            window.location.assign(fnListUrl());
                            return null;
                        }

                        return response.text();
                    })
                    .then((html) => {
                        if (html === null) {
                            return;
                        }

                        pending = false;

                        // Swapping the refused markup back in keeps the dialog
                        // open instead of closing and reopening it.
                        if (!fnSwap(html, `#${modal.id} ${options.bodySelector}`)) {
                            form.submit();
                            return;
                        }

                        const firstInvalid =
                            modal.querySelector<HTMLElement>(".input-validation-error");
                        firstInvalid?.focus();
                        firstInvalid?.scrollIntoView({ block: "nearest" });
                    })
                    .catch(() => {
                        pending = false;
                        form.submit();
                    });
            });
        }

        return { load: fnLoad, field: fnField, syncAction: fnSyncAction };
    };

    if (editModal instanceof HTMLElement) {

        const title = document.getElementById("rate-modal-title");
        const fullPageLink = document.getElementById("rate-full-page");
        const form = editModal.querySelector("form");

        // The fields arrive after the dialog is shown, so focus waits for them.
        let focusAfterLoad = false;

        /**
         * Finds a named field in the edit dialog.
         * @param name Value of `data-rate-field`.
         * @returns Matching input, or `null` when none exists.
         */
        const fnField = (name: string): HTMLInputElement | null =>
            editModal.querySelector<HTMLInputElement>(`[data-rate-field="${name}"]`);

        /**
         * Focuses the first editable field after the dialog markup is in place.
         */
        const fnFocusFirstField = (): void => {
            const name = fnField("name");

            // A new rate starts in the name. An existing rate cannot rename, so the amount is selected.
            if (name && !name.readOnly) {
                name.focus();
                return;
            }

            const amount = fnField("amount");

            if (!amount) {
                return;
            }

            fnApplyAmountFormat(amount);
            amount.focus();
            // Selecting after the focus turn keeps the two decimal places highlighted.
            requestAnimationFrame(() => amount.select());
        };

        // The modal focus trap runs when the dialog finishes opening and would
        // otherwise leave focus on the dialog itself.
        /**
         * Focuses the first field after the dialog is visible.
         */
        const fnFocusWhenShown = (): void => {
            if (!editModal.classList.contains("show")) {
                return;
            }

            requestAnimationFrame(fnFocusFirstField);
        };

        // Point the escape hatch at the same rate and back to this list view,
        // including the current scroll offset.
        /**
         * Updates the full-page edit link for the rate currently in the dialog.
         */
        const fnUpdateFullPageLink = (): void => {

            if (!(fullPageLink instanceof HTMLAnchorElement)) {
                return;
            }

            const editUrl = fullPageLink.dataset.rateEditUrl;

            if (!editUrl) {
                return;
            }

            const target = new URL(editUrl, window.location.origin);
            const name = fnField("original-name")?.value ?? "";
            const effective = fnField("original-effective")?.value ?? "";

            if (name && effective) {
                target.searchParams.set("name", name);
                target.searchParams.set("effectiveDate", effective);
            }

            const returnUrl = new URL(window.location.href);
            returnUrl.searchParams.set("scroll", fnScrollOffset());
            target.searchParams.set("returnUrl", returnUrl.pathname + returnUrl.search);

            fullPageLink.href = target.pathname + target.search;
        };

        const dialog = fnCreateDialog({
            modal: editModal,
            bodySelector: "[data-rate-form-body]",
            missingMessage: "This rate no longer exists. Refresh the page to see the current list.",
            afterSwap: () => {
                // Validation attributes come with the swapped markup, so the
                // validator has to be rebuilt against the new inputs.
                if (form instanceof HTMLFormElement) {
                    parse(form);
                }

                fnUpdateFullPageLink();
                fnFormatAmounts(editModal);

                if (focusAfterLoad) {
                    focusAfterLoad = false;
                    fnFocusWhenShown();
                }
            }
        });

        editModal.addEventListener("show.bs.modal", (event) => {

            const source = fnTrigger(event);

            // Without a trigger the server reopened the dialog, so the posted
            // values and their validation messages must stay.
            if (!source) {
                dialog.syncAction();
                fnUpdateFullPageLink();
                return;
            }

            const editing = source.dataset.rateAction !== "create";

            if (title) {
                title.textContent = editing ? "Edit rate" : "New rate";
            }

            focusAfterLoad = true;
            
            dialog.load(
                editing ? source.dataset.rateName ?? "" : "",
                editing ? source.dataset.rateEffective ?? "" : "");
        });

        editModal.addEventListener("shown.bs.modal", () => {
            // Fields already present means the server reopened the dialog.
            // A load that finished during the open animation is focused again
            // here, after the focus trap, so a new rate still starts in the name.
            if (!focusAfterLoad) {
                fnFocusWhenShown();
            }
        });

        if (editModal.dataset.rateOpen === "true") {
            bootstrap.Modal.getOrCreateInstance(editModal).show();
        }
    }

    if (deleteModal instanceof HTMLElement) {

        const dialog = fnCreateDialog({
            modal: deleteModal,
            bodySelector: "[data-rate-delete-body]",
            missingMessage: "This rate no longer exists, so there is nothing to delete. " +
                "Refresh the page to see the current list."
        });

        deleteModal.addEventListener("show.bs.modal", (event) => {

            const source = fnTrigger(event);

            // Without a trigger the server reopened the dialog to report that
            // the row changed, so that markup must stay.
            if (!source) {
                dialog.syncAction();
                return;
            }

            dialog.load(
                source.dataset.rateName ?? "",
                source.dataset.rateEffective ?? "");
        });

        deleteModal.addEventListener("shown.bs.modal", () => {

            const keepRate = deleteModal.querySelector<HTMLButtonElement>(
                ".modal-footer button[data-bs-dismiss='modal']");

            // The focus trap leaves focus on the dialog. Keep rate is the safe choice.
            requestAnimationFrame(() => keepRate?.focus());
        });

        if (deleteModal.dataset.rateOpen === "true") {
            bootstrap.Modal.getOrCreateInstance(deleteModal).show();
        }
    }

    fnFormatAmounts(document);

    // The full-page form has no dialog. A new rate starts in the name.
    // An existing rate cannot rename, so the amount is selected, as in the modal.
    /**
     * Finds a rate field that is not inside the edit dialog.
     * @param fieldName Value of `data-rate-field`.
     * @returns Matching input, or `null` when none exists.
     */
    const fnStandaloneField = (fieldName: string): HTMLInputElement | null => {
        const fields = document.querySelectorAll<HTMLInputElement>(`[data-rate-field="${fieldName}"]`);

        for (const field of fields) {
            if (field.closest("#rate-modal") === null) {
                return field;
            }
        }

        return null;
    };

    const standaloneName = fnStandaloneField("name");

    if (standaloneName && !standaloneName.readOnly) {
        standaloneName.focus();
    } else if (standaloneName) {
        const standaloneAmount = fnStandaloneField("amount");

        if (standaloneAmount) {
            fnApplyAmountFormat(standaloneAmount);
            standaloneAmount.focus();
            requestAnimationFrame(() => standaloneAmount.select());
        }
    }
});
