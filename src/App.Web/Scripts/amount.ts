/**
 * Two-decimal amount input behavior shared by the rate form and other pages.
 * input elements opt in by adding the `data-amount` attribute.
 */

/**
 * Reports whether an event target is an amount input.
 * @param target Event target to inspect.
 * @returns `true` when the target is an `HTMLInputElement` with a `data-amount` attribute.
 */
const fnIsAmount = (target: EventTarget | null): target is HTMLInputElement =>
    target instanceof HTMLInputElement
    && target.hasAttribute("data-amount");                                                                              // {NOTE} unfiled/bBTM9RxscQSn35fB1gizSk.md {EDIT} {DELETE}

/**
 * Cancels an insert into an amount field when the resulting text would not be a
 * two-decimal amount. Amount stays a text field so `12.50` can remain on screen.
 * Inserts may keep a leading minus, digits, and at most two digits after the decimal.
 * @param event `beforeinput` event whose `data` is the text about to be inserted.
 */
document.addEventListener("beforeinput", (event) => {
    if (!fnIsAmount(event.target)) {
        return;
    }

    if (!event.data) {
        return;
    }

    const start = event.target.selectionStart ?? event.target.value.length;                                             // {NOTE} unfiled/iHErH3BsjWSRX4ezUpXr7i.md {EDIT} {DELETE}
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
const fnFormatAsTwoDecimalAmount = (text: string): string | null => {
    const match = /^(-?)(\d+)(?:\.(\d{0,2}))?$/.exec(text.trim());                                                      // {NOTE} unfiled/uUBqcat2Tr6KT38GGzgjVU.md {EDIT} {DELETE}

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
    const formatted = fnFormatAsTwoDecimalAmount(amount.value);

    if (formatted === null) {
        return;
    }

    amount.value = formatted;
};

/**
 * Select all HtmlInputElements under the specified node and calls fnApplyAmountFormat on each to pad the amount to two decimal places.
 * @param node Document or element that contains the amount inputs.
 */
const fnFormatAmounts = (node: ParentNode): void => {
    node.querySelectorAll<HTMLInputElement>("[data-amount]").forEach(fnApplyAmountFormat);
};

document.addEventListener("focusout", (event) => {
    if (!fnIsAmount(event.target)) {
        return;
    }

    fnApplyAmountFormat(event.target);
});

document.addEventListener("DOMContentLoaded", () => fnFormatAmounts(document));

export { fnApplyAmountFormat, fnFormatAmounts };
