/**
 * Client-side comparison of one date field with another. The server emits the
 * other field name, the comparison token, and the message through
 * `data-val-datecompare-*` attributes.
 */
import { addMethod } from "./unobtrusive-validation.js";

/** Rule name that matches `data-val-datecompare`. */
const rule = "datecompare";

/**
 * Reports whether a value is an ISO date of the form `yyyy-MM-dd`.
 * @param value Field text to inspect.
 * @returns `true` when the value is a complete ISO date string.
 */
const isIsoDate = (value: string | undefined | null): value is string =>
    typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);

/**
 * Reads the other date field named by the rule.
 * A name that starts with `*.` is resolved against the current field prefix.
 * @param element Date input being validated.
 * @param otherName Other field name from `data-val-datecompare-other`.
 * @returns Other field text, or an empty string when the field cannot be found.
 */
const otherValue = (element: HTMLInputElement, otherName: string | undefined): string => {
    if (!otherName || !element.form) {
        return "";
    }

    const prefix = element.name.substring(0, element.name.lastIndexOf(".") + 1);
    const name = otherName.startsWith("*.") ? otherName.replace("*.", prefix) : otherName;
    return element.form.querySelector<HTMLInputElement>(`[name="${CSS.escape(name)}"]`)?.value ?? "";
};

/**
 * Applies a comparison token to two ISO date strings.
 * @param value Date being validated.
 * @param other Date from the other field.
 * @param comparison Token such as `gt` or `gte`.
 * @returns `true` when the comparison holds, or when the token is unknown.
 */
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

/**
 * Passes when either date is incomplete, or when the two dates satisfy
 * `params.comparison`.
 */
addMethod(
    rule,
    (value: string, element: HTMLInputElement, params: Record<string, string>) => {
        const other : string = otherValue(element, params.other);
        return !isIsoDate(value) || !isIsoDate(other) || matches(value, other, params.comparison);
    });
