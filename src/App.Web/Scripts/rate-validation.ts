// Client-side cancel-date checks. Every boundary and message comes from the
// server through data-val-ratecancel-* attributes, so the business values live
// only in RateRules.
(() => {
    const jq = (window as unknown as { jQuery?: any }).jQuery;
    if (!jq?.validator?.unobtrusive) {
        return;
    }

    const rule = "ratecancel";

    interface RateCancelParams {
        other?: HTMLInputElement;
        max: string;
        sentinel: string;
        aftermessage: string;
        maxmessage: string;
    }

    // ISO dates compare the same lexicographically and chronologically, so no
    // parsing or time zone handling is needed.
    const isIsoDate = (value: string | undefined | null): value is string =>
        typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);

    const isBeforeEffective = (value: string, params: RateCancelParams): boolean => {
        const effective = params.other?.value;
        return isIsoDate(effective) && value <= effective;
    };

    const isBeyondHorizon = (value: string, params: RateCancelParams): boolean =>
        value !== params.sentinel && isIsoDate(params.max) && value > params.max;

    jq.validator.addMethod(
        rule,
        (value: string, _element: HTMLInputElement, params: RateCancelParams): boolean =>
            !isIsoDate(value) || (!isBeforeEffective(value, params) && !isBeyondHorizon(value, params)),
        (params: RateCancelParams, element: HTMLInputElement): string =>
            isBeforeEffective(element.value, params) ? params.aftermessage : params.maxmessage);

    const modelPrefix = (fieldName: string): string =>
        fieldName.substring(0, fieldName.lastIndexOf(".") + 1);

    const resolveName = (value: string, prefix: string): string =>
        value.indexOf("*.") === 0 ? value.replace("*.", prefix) : value;

    const escapeName = (value: string): string =>
        value.replace(/([!"#$%&'()*+,./:;<=>?@[\\\]^`{|}~])/g, "\\$1");

    jq.validator.unobtrusive.adapters.add(
        rule,
        ["other", "max", "sentinel", "aftermessage", "maxmessage"],
        (options: any): void => {
            const otherName = resolveName(options.params.other, modelPrefix(options.element.name));
            const other = jq(options.form)
                .find(":input")
                .filter(`[name='${escapeName(otherName)}']`)[0] as HTMLInputElement | undefined;

            options.rules[rule] = {
                other,
                max: options.params.max,
                sentinel: options.params.sentinel,
                aftermessage: options.params.aftermessage,
                maxmessage: options.params.maxmessage,
            } satisfies RateCancelParams;

            // Recheck the cancel date when the effective date changes, the way
            // the built-in equalTo rule watches its target field.
            if (other && !other.dataset.rateCancelWatched) {
                other.dataset.rateCancelWatched = "true";
                other.addEventListener("change", () => jq(options.element).valid());
            }
        });
})();
