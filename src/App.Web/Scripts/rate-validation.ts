// Client-side cancel-date horizon check. Every boundary and message comes from
// the server through data-val-ratecancel-* attributes, so the business values
// live only in RateRules.
import { addMethod } from "./unobtrusive-validation.js";
import "./date-validation.js";

const rule = "ratecancel";

const isIsoDate = (value: string | undefined | null): value is string =>
    typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);

const isBeyondHorizon = (value: string, params: Record<string, string>): boolean =>
    value !== params.sentinel && isIsoDate(params.max) && value > params.max;

addMethod(
    rule,
    (value, _element, params) =>
        !isIsoDate(value) || !isBeyondHorizon(value, params));
