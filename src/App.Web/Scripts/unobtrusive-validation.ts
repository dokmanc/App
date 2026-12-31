/**
 * Client-side unobtrusive validation for ASP.NET `data-val-*` attributes.
 * Rules are registered by name, then `parse` binds forms and `valid` checks them.
 */

/**
 * Extra settings for one validation rule. Every key and value is a string taken
 * from a `data-val-{rule}-{param}` attribute.
 */
type ValidationParams = Record<string, string>;                                                                         // {NOTE} unfiled/wMNyZNCRfLf1yUeeA5AnRj.md {EDIT} {DELETE}

/**
 * Client check for one rule.
 * @param value Current field text.
 * @param element Input being validated.
 * @param params Settings parsed from the field's `data-val-*` attributes.
 * @returns `true` when the field passes this rule.
 */
type RuleMethod = (                                                                                                     // {NOTE} unfiled/2hq2pZE4P8qxspkZWyh2MJ.md {EDIT} {DELETE}
    value: string,
    element: HTMLInputElement,
    params: ValidationParams) => boolean;

/**
 * Builds the error text for a failed rule.
 * @param params Settings parsed from the field's `data-val-*` attributes.
 * @param element Input being validated.
 * @returns Message to show under the field.
 */
type MessageMethod = (
    params: ValidationParams,
    element: HTMLInputElement) => string;

/**
 * One rule collected from a field's `data-val-*` attributes.
 */
interface RuleDefinition {
    /** Rule name, such as `required` or `datecompare`. */
    name: string;
    /** Error text from the `data-val-{rule}` attribute. */
    message: string;
    /** Extra settings from `data-val-{rule}-{param}` attributes. */
    params: ValidationParams;
}

/** Registered checks, keyed by rule name. */
const methods = new Map<string, { method: RuleMethod; message?: MessageMethod }>();
/** Forms that already have a submit handler. */
const boundForms = new WeakSet<HTMLFormElement>();
/** Inputs that already have input and change handlers. */
const boundInputs = new WeakSet<HTMLInputElement>();
/** Other fields that already revalidate a dependent input on change. */
const watchedOthers = new WeakSet<HTMLInputElement>();

/**
 * Registers a named client validation rule.
 * @param name Rule name matching a `data-val-{name}` attribute.
 * @param method Check that returns whether the field passes.
 * @param message Optional builder for the error text.
 */
const addMethod = (name: string, method: RuleMethod, message?: MessageMethod): void => {
    methods.set(name, { method, message });
};

/**
 * Reports whether a value is empty or only whitespace.
 * @param value Field text to inspect.
 * @returns `true` when the trimmed value has no characters.
 */
const isEmpty = (value: string): boolean => value.trim().length === 0;

/** Rejects a blank or whitespace-only field. */
addMethod("required", (value) => !isEmpty(value));

/** Accepts an empty value, or a number that may use thousands commas. */
addMethod("number", (value) =>
    isEmpty(value) || /^-?(?:\d+|\d{1,3}(?:,\d{3})+)?(?:\.\d+)?$/.test(value));

/**
 * Checks character length against `params.min` and `params.max`.
 * An empty value passes so a required check can own that case.
 */
addMethod("length", (value, _element, params) => {                                                                      // {NOTE} unfiled/tRb2PHXdY8HBe6z6CCE4XZ.md {EDIT} {DELETE}
    if (isEmpty(value)) {
        return true;
    }

    const length = value.length;

    if (params.min && length < Number(params.min)) {
        return false;
    }

    if (params.max && length > Number(params.max)) {
        return false;
    }

    return true;
});

/**
 * Checks a numeric value against `params.min` and `params.max`.
 * An empty value passes so a required check can own that case.
 */
addMethod("range", (value, _element, params) => {
    if (isEmpty(value)) {
        return true;
    }

    const number = Number(value);

    if (Number.isNaN(number)) {
        return false;
    }

    if (params.min && number < Number(params.min)) {
        return false;
    }

    if (params.max && number > Number(params.max)) {
        return false;
    }

    return true;
});

/**
 * Reads the model prefix from a field name, including the trailing dot.
 * `Form.CancelDate` yields `Form.`.
 * @param fieldName Posted input name.
 * @returns Prefix used to resolve `*.Property` references.
 */
const modelPrefix = (fieldName: string): string =>
    fieldName.substring(0, fieldName.lastIndexOf(".") + 1);

/**
 * Resolves a `*.Property` reference against the current field prefix.
 * @param value Other-field name from a rule parameter.
 * @param prefix Model prefix of the field being validated.
 * @returns Absolute input name to look up.
 */
const resolveName = (value: string, prefix: string): string =>
    value.startsWith("*.") ? value.replace("*.", prefix) : value;

/**
 * Finds an input on a form by its posted name.
 * @param form Form that owns the field.
 * @param name Input `name` attribute.
 * @returns Matching input, or `null` when none exists.
 */
const findField = (form: HTMLFormElement, name: string): HTMLInputElement | null =>
    form.querySelector<HTMLInputElement>(`[name="${CSS.escape(name)}"]`);

/**
 * Collects validation rules from an input's `data-val-*` attributes.
 * `data-val-length` supplies the message. `data-val-length-max` supplies `params.max`.
 * @param input Field whose attributes are read.
 * @returns Rules in the order their attributes first appear.
 */
const rulesFor = (input: HTMLInputElement): RuleDefinition[] => {
    const rules: RuleDefinition[] = [];
    const groups = new Map<string, RuleDefinition>();

    for (const attribute of input.attributes) {
        const match = /^data-val-([a-z0-9]+)(?:-(.+))?$/i.exec(attribute.name);

        if (!match || match[1] === "if" || match[1].startsWith("msg")) {
            continue;
        }

        const name = match[1];
        const param = match[2];
        let rule = groups.get(name);

        if (!rule) {
            rule = { name, message: "", params: {} };
            groups.set(name, rule);
            rules.push(rule);
        }

        if (param) {
            rule.params[param] = attribute.value;
        }
        else {
            rule.message = attribute.value;
        }
    }

    return rules;
};

/**
 * Finds the validation message element for an input.
 * @param input Field whose message container is needed.
 * @returns Element marked `data-valmsg-for`, or `null` when none exists.
 */
const messageFor = (input: HTMLInputElement): HTMLElement | null => {
    const form = input.form;

    if (!form) {
        return null;
    }

    return form.querySelector<HTMLElement>(`[data-valmsg-for="${CSS.escape(input.name)}"]`);
};

/**
 * Marks a field invalid and writes the error text.
 * @param input Field that failed validation.
 * @param message Error text to display.
 */
const showError = (input: HTMLInputElement, message: string): void => {
    input.classList.add("input-validation-error");
    input.classList.remove("input-validation-valid");
    input.setAttribute("aria-invalid", "true");

    const container = messageFor(input);

    if (!container) {
        return;
    }

    container.classList.add("field-validation-error");
    container.classList.remove("field-validation-valid");
    container.textContent = message;
};

/**
 * Clears the invalid state and error text for a field.
 * @param input Field that passed validation.
 */
const clearError = (input: HTMLInputElement): void => {
    input.classList.remove("input-validation-error");
    input.classList.add("input-validation-valid");
    input.removeAttribute("aria-invalid");

    const container = messageFor(input);

    if (!container) {
        return;
    }

    container.classList.remove("field-validation-error");
    container.classList.add("field-validation-valid");
    container.textContent = "";
};

/**
 * Runs every registered rule on one input and updates its error display.
 * @param input Field to validate.
 * @returns `true` when every registered rule passes.
 */
const validateElement = (input: HTMLInputElement): boolean => {
    for (const rule of rulesFor(input)) {
        const definition = methods.get(rule.name);

        if (!definition) {
            continue;
        }

        if (!definition.method(input.value, input, rule.params)) {
            const message = definition.message?.(rule.params, input) ?? rule.message;
            showError(input, message);
            return false;
        }
    }

    clearError(input);
    return true;
};

/**
 * Revalidates a field when the other field it depends on changes.
 * @param input Field that owns the comparison rule.
 * @param otherName Other field name, which may start with `*.`.
 */
const watchOther = (input: HTMLInputElement, otherName: string): void => {
    const form = input.form;

    if (!form) {
        return;
    }

    const other = findField(form, resolveName(otherName, modelPrefix(input.name)));

    if (!other || watchedOthers.has(other)) {
        return;
    }

    watchedOthers.add(other);
    other.addEventListener("change", () => validateElement(input));
};

/**
 * Attaches live validation to one input.
 * @param input Field marked `data-val=true`.
 */
const bindInput = (input: HTMLInputElement): void => {
    if (boundInputs.has(input)) {
        return;
    }

    boundInputs.add(input);
    input.addEventListener("input", () => validateElement(input));
    input.addEventListener("change", () => validateElement(input));

    for (const rule of rulesFor(input)) {
        if (rule.params.other) {
            watchOther(input, rule.params.other);
        }
    }
};

/**
 * Validates every `data-val=true` input on a form.
 * @param form Form to check.
 * @returns `true` when every marked field passes.
 */
const valid = (form: HTMLFormElement): boolean => {                                                                     // {NOTE} unfiled/o7nRLmjg1G9vKPG8zEBY8E.md {EDIT} {DELETE}
    let ok = true;

    form.querySelectorAll<HTMLInputElement>("[data-val=true]").forEach((input) => {
        if (!validateElement(input)) {
            ok = false;
        }
    });

    return ok;
};

/**
 * Binds submit handling and field validation under a root node.
 * @param root Document or element that contains the forms. Defaults to `document`.
 */
const parse = (root: ParentNode = document): void => {
    root.querySelectorAll("form").forEach((form) => {
        if (!boundForms.has(form)) {
            boundForms.add(form);
            form.addEventListener("submit", (event) => {
                if (!valid(form)) {
                    event.preventDefault();
                    form.querySelector<HTMLElement>(".input-validation-error")?.focus();
                }
            });
        }

        form.querySelectorAll<HTMLInputElement>("[data-val=true]").forEach(bindInput);
    });
};

export { addMethod, parse, valid };                                                                                     // {NOTE} unfiled/iRxYhniYpxqt4gceDocy6n.md {EDIT} {DELETE}
export type { MessageMethod, RuleMethod, ValidationParams };

document.addEventListener("DOMContentLoaded", () => parse());
