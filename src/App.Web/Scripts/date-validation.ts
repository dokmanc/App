// Client-side comparison of one date field with another. The server emits the
// other field name, the comparison token, and the message through
// data-val-datecompare-* attributes.
import { addMethod } from "./unobtrusive-validation.js";

const rule = "datecompare";

const isIsoDate = (value: string | undefined | null): value is string =>
    typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);

const otherValue = (element: HTMLInputElement, otherName: string | undefined): string => {
    if (!otherName || !element.form) {
        return "";
    }

    const prefix = element.name.substring(0, element.name.lastIndexOf(".") + 1);
    const name = otherName.startsWith("*.") ? otherName.replace("*.", prefix) : otherName;
    return element.form.querySelector<HTMLInputElement>(`[name="${CSS.escape(name)}"]`)?.value ?? "";
};

const matches = (value: string, other: string, comparison: string | undefined): boolean => {
    switch (comparison) {
        case "eq":
            return value === other;
        case "neq":
            return value !== other;
        case "gt":
            return value > other;
        case "gte":
            return value >= other;
        case "lt":
            return value < other;
        case "lte":
            return value <= other;
        default:
            return true;
    }
};

addMethod(
    rule,
    (value: string, element: HTMLInputElement, params: Record<string, string>) => {
        const other : string = otherValue(element, params.other);
        return !isIsoDate(value) || !isIsoDate(other) || matches(value, other, params.comparison);
    });
