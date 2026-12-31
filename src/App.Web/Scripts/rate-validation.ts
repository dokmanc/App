/**
 * Client-side cancel-date horizon check. Every boundary and message comes from
 * the server through `data-val-ratecancel-*` attributes, so the business values
 * live only in `RateRules`.
 */
import { addMethod } from "./unobtrusive-validation.js";
import "./date-validation.js";

/** Rule name that matches `data-val-ratecancel`. */
const rule = "ratecancel";

/**
 * Reports whether a value is an ISO date of the form `yyyy-MM-dd`.
 * @param value Field text to inspect.
 * @returns `true` when the value is a complete ISO date string.
 */
const isIsoDate = (value: string | undefined | null): value is string =>
    typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);

/**
 * Reports whether a cancel date is later than the allowed horizon.
 * The never-cancels sentinel is always allowed.
 * @param value Cancel date being validated.
 * @param params Rule settings, including `sentinel` and `max`.
 * @returns `true` when the date is beyond `params.max`.
 */
const isBeyondHorizon = (value: string, params: Record<string, string>): boolean =>
    value !== params.sentinel && isIsoDate(params.max) && value > params.max;

/**
 * Passes when the cancel date is incomplete, the never-cancels sentinel, or
 * on or before `params.max`.
 */
addMethod(
    rule,
    (value, _element, params) =>
        !isIsoDate(value) || !isBeyondHorizon(value, params));
