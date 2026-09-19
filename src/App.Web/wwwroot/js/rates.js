"use strict";
document.addEventListener("DOMContentLoaded", () => {
    var _a, _b;
    const editModal = document.getElementById("rate-modal");
    const deleteModal = document.getElementById("rate-delete-modal");
    const pageContainer = document.getElementById("page-container");
    const jquery = () => window.jQuery;
    const fnTrigger = (event) => {
        if (!('relatedTarget' in event))
            return null;
        const related = event.relatedTarget;
        return related instanceof HTMLElement ? related : null;
    };
    const fnScrollOffset = () => { var _a; return String(Math.round((_a = pageContainer === null || pageContainer === void 0 ? void 0 : pageContainer.scrollTop) !== null && _a !== void 0 ? _a : 0)); };
    /**
     * Both dialogs work the same way: they read current values from the server
     * when they open, swap that markup in, and post through fetch so a refused
     * write can redisplay without the dialog closing.
     */
    const fnCreateDialog = (options) => {
        var _a;
        const modal = options.modal;
        const form = modal.querySelector("form");
        const body = modal.querySelector(".modal-body");
        const action = modal.querySelector('button[type="submit"]');
        const url = (_a = modal.dataset.rateFormUrl) !== null && _a !== void 0 ? _a : window.location.pathname;
        let pending = false;
        const fnField = (name) => modal.querySelector(`[data-rate-field="${name}"], [data-rate-delete-field="${name}"]`);
        // A row that is gone cannot be written, so the button follows the markup.
        const fnSyncAction = () => {
            if (!action) {
                return;
            }
            const rendered = modal.querySelector(options.bodySelector);
            action.disabled = rendered instanceof HTMLElement
                ? rendered.dataset.rateMissing === "true"
                : true;
        };
        const fnSwap = (html, selector) => {
            var _a;
            const parsed = new DOMParser().parseFromString(html, "text/html");
            const replacement = parsed.querySelector(selector);
            if (!replacement || !body) {
                return false;
            }
            body.innerHTML = replacement.outerHTML;
            fnSyncAction();
            (_a = options.afterSwap) === null || _a === void 0 ? void 0 : _a.call(options);
            return true;
        };
        const fnShowMessage = (message) => {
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
        const fnLoad = (name, effective) => {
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
        const fnReload = () => { var _a, _b, _c, _d; var _e, _f, _g, _h; return fnLoad((_f = (_e = (_a = fnField("original-name")) === null || _a === void 0 ? void 0 : _a.value) !== null && _e !== void 0 ? _e : (_b = fnField("name")) === null || _b === void 0 ? void 0 : _b.value) !== null && _f !== void 0 ? _f : "", (_h = (_g = (_c = fnField("original-effective")) === null || _c === void 0 ? void 0 : _c.value) !== null && _g !== void 0 ? _g : (_d = fnField("effective")) === null || _d === void 0 ? void 0 : _d.value) !== null && _h !== void 0 ? _h : ""); };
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
            const fnListUrl = () => {
                const current = new URL(window.location.href);
                current.searchParams.set("scroll", fnScrollOffset());
                return current.pathname + current.search;
            };
            form.addEventListener("submit", (event) => {
                const jq = jquery();
                if (jq && typeof jq(form).valid === "function" && !jq(form).valid()) {
                    event.preventDefault();
                    return;
                }
                event.preventDefault();
                if (pending) {
                    return;
                }
                const scrollInput = form.querySelector("input[data-scroll-input]");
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
                    const firstInvalid = modal.querySelector(".input-validation-error");
                    firstInvalid === null || firstInvalid === void 0 ? void 0 : firstInvalid.focus();
                    firstInvalid === null || firstInvalid === void 0 ? void 0 : firstInvalid.scrollIntoView({ block: "nearest" });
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
        const fnField = (name) => editModal.querySelector(`[data-rate-field="${name}"]`);
        const fnFocusFirstField = () => {
            var _a;
            const name = fnField("name");
            (_a = (name && !name.readOnly ? name : fnField("amount"))) === null || _a === void 0 ? void 0 : _a.focus();
        };
        // Point the escape hatch at the same rate and back to this list view,
        // including the current scroll offset.
        const fnUpdateFullPageLink = () => {
            var _a, _b;
            var _c, _d;
            if (!(fullPageLink instanceof HTMLAnchorElement)) {
                return;
            }
            const editUrl = fullPageLink.dataset.rateEditUrl;
            if (!editUrl) {
                return;
            }
            const target = new URL(editUrl, window.location.origin);
            const name = (_c = (_a = fnField("original-name")) === null || _a === void 0 ? void 0 : _a.value) !== null && _c !== void 0 ? _c : "";
            const effective = (_d = (_b = fnField("original-effective")) === null || _b === void 0 ? void 0 : _b.value) !== null && _d !== void 0 ? _d : "";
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
                var _a;
                // Validation attributes come with the swapped markup, so the
                // validator has to be rebuilt against the new inputs.
                const jq = jquery();
                if (form instanceof HTMLFormElement && ((_a = jq === null || jq === void 0 ? void 0 : jq.validator) === null || _a === void 0 ? void 0 : _a.unobtrusive)) {
                    jq(form).removeData("validator").removeData("unobtrusiveValidation");
                    jq.validator.unobtrusive.parse(form);
                }
                fnUpdateFullPageLink();
                if (focusAfterLoad) {
                    focusAfterLoad = false;
                    fnFocusFirstField();
                }
            }
        });
        editModal.addEventListener("show.bs.modal", (event) => {
            var _a, _b;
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
            dialog.load(editing ? (_a = source.dataset.rateName) !== null && _a !== void 0 ? _a : "" : "", editing ? (_b = source.dataset.rateEffective) !== null && _b !== void 0 ? _b : "" : "");
        });
        editModal.addEventListener("shown.bs.modal", () => {
            // Fields already present means the server reopened the dialog.
            if (!focusAfterLoad) {
                fnFocusFirstField();
            }
        });
        if (editModal.dataset.rateOpen === "true") {
            const modal = (_a = window.bootstrap) === null || _a === void 0 ? void 0 : _a.Modal;
            modal === null || modal === void 0 ? void 0 : modal.getOrCreateInstance(editModal).show();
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
            var _a, _b;
            const source = fnTrigger(event);
            // Without a trigger the server reopened the dialog to report that
            // the row changed, so that markup must stay.
            if (!source) {
                dialog.syncAction();
                return;
            }
            dialog.load((_a = source.dataset.rateName) !== null && _a !== void 0 ? _a : "", (_b = source.dataset.rateEffective) !== null && _b !== void 0 ? _b : "");
        });
        if (deleteModal.dataset.rateOpen === "true") {
            const modal = (_b = window.bootstrap) === null || _b === void 0 ? void 0 : _b.Modal;
            modal === null || modal === void 0 ? void 0 : modal.getOrCreateInstance(deleteModal).show();
        }
    }
});
//# sourceMappingURL=rates.js.map