"use strict";
// Client-side cancel-date checks. Every boundary and message comes from the
// server through data-val-ratecancel-* attributes, so the business values live
// only in RateRules.
(() => {
    var _a;
    const jq = window.jQuery;
    if (!((_a = jq === null || jq === void 0 ? void 0 : jq.validator) === null || _a === void 0 ? void 0 : _a.unobtrusive)) {
        return;
    }
    const rule = "ratecancel";
    // ISO dates compare the same lexicographically and chronologically, so no
    // parsing or time zone handling is needed.
    const isIsoDate = (value) => typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);
    const isBeforeEffective = (value, params) => {
        var _a;
        const effective = (_a = params.other) === null || _a === void 0 ? void 0 : _a.value;
        return isIsoDate(effective) && value <= effective;
    };
    const isBeyondHorizon = (value, params) => value !== params.sentinel && isIsoDate(params.max) && value > params.max;
    jq.validator.addMethod(rule, (value, _element, params) => !isIsoDate(value) || (!isBeforeEffective(value, params) && !isBeyondHorizon(value, params)), (params, element) => isBeforeEffective(element.value, params) ? params.aftermessage : params.maxmessage);
    const modelPrefix = (fieldName) => fieldName.substring(0, fieldName.lastIndexOf(".") + 1);
    const resolveName = (value, prefix) => value.indexOf("*.") === 0 ? value.replace("*.", prefix) : value;
    const escapeName = (value) => value.replace(/([!"#$%&'()*+,./:;<=>?@[\\\]^`{|}~])/g, "\\$1");
    jq.validator.unobtrusive.adapters.add(rule, ["other", "max", "sentinel", "aftermessage", "maxmessage"], (options) => {
        const otherName = resolveName(options.params.other, modelPrefix(options.element.name));
        const other = jq(options.form)
            .find(":input")
            .filter(`[name='${escapeName(otherName)}']`)[0];
        options.rules[rule] = {
            other,
            max: options.params.max,
            sentinel: options.params.sentinel,
            aftermessage: options.params.aftermessage,
            maxmessage: options.params.maxmessage,
        };
        // Recheck the cancel date when the effective date changes, the way
        // the built-in equalTo rule watches its target field.
        if (other && !other.dataset.rateCancelWatched) {
            other.dataset.rateCancelWatched = "true";
            other.addEventListener("change", () => jq(options.element).valid());
        }
    });
})();
//# sourceMappingURL=rate-validation.js.map