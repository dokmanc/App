type ValidationParams = Record<string, string>;                                                                         // {NOTE} unfiled/wMNyZNCRfLf1yUeeA5AnRj.md {EDIT} {DELETE}

type RuleMethod = (                                                                                                     // {NOTE} unfiled/2hq2pZE4P8qxspkZWyh2MJ.md {EDIT} {DELETE}
    value: string,
    element: HTMLInputElement,
    params: ValidationParams) => boolean;

type MessageMethod = (
    params: ValidationParams,
    element: HTMLInputElement) => string;

interface RuleDefinition {
    name: string;
    message: string;
    params: ValidationParams;
}

interface UnobtrusiveValidation {
    addMethod(name: string, method: RuleMethod, message?: MessageMethod): void;
    parse(root?: ParentNode): void;
    valid(form: HTMLFormElement): boolean;
}                                                                                                                       // {NOTE} unfiled/iRxYhniYpxqt4gceDocy6n.md {EDIT} {DELETE}

const methods = new Map<string, { method: RuleMethod; message?: MessageMethod }>();
const boundForms = new WeakSet<HTMLFormElement>();
const boundInputs = new WeakSet<HTMLInputElement>();
const watchedOthers = new WeakSet<HTMLInputElement>();

const addMethod = (name: string, method: RuleMethod, message?: MessageMethod): void => {
    methods.set(name, { method, message });
};

const isEmpty = (value: string): boolean => value.trim().length === 0;

addMethod("required", (value) => !isEmpty(value));

addMethod("number", (value) =>
    isEmpty(value) || /^-?(?:\d+|\d{1,3}(?:,\d{3})+)?(?:\.\d+)?$/.test(value));

addMethod("length", (value, _element, params) => {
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

const modelPrefix = (fieldName: string): string =>
    fieldName.substring(0, fieldName.lastIndexOf(".") + 1);

const resolveName = (value: string, prefix: string): string =>
    value.startsWith("*.") ? value.replace("*.", prefix) : value;

const findField = (form: HTMLFormElement, name: string): HTMLInputElement | null =>
    form.querySelector<HTMLInputElement>(`[name="${CSS.escape(name)}"]`);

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

const messageFor = (input: HTMLInputElement): HTMLElement | null => {
    const form = input.form;

    if (!form) {
        return null;
    }

    return form.querySelector<HTMLElement>(`[data-valmsg-for="${CSS.escape(input.name)}"]`);
};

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

const valid = (form: HTMLFormElement): boolean => {
    let ok = true;

    form.querySelectorAll<HTMLInputElement>("[data-val=true]").forEach((input) => {
        if (!validateElement(input)) {
            ok = false;
        }
    });

    return ok;
};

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

export { addMethod, parse, valid };
export type { MessageMethod, RuleMethod, UnobtrusiveValidation, ValidationParams };

document.addEventListener("DOMContentLoaded", () => parse());
