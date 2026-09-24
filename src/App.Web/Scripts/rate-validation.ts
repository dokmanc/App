// Client-side cancel-date checks. Every boundary and message comes from the
// server through data-val-ratecancel-* attributes, so the business values live
// only in RateRules.
(() => {
    const validation = (window as unknown as {
        unobtrusiveValidation?: {
            addMethod(
                name: string,
                method: (value: string, element: HTMLInputElement, params: Record<string, string>) => boolean,
                message?: (params: Record<string, string>, element: HTMLInputElement) => string): void;
        };
    }).unobtrusiveValidation;

    if (!validation) {
        return;
    }

    const rule = "ratecancel";

    const isIsoDate = (value: string | undefined | null): value is string =>
        typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value);

    const otherValue = (element: HTMLInputElement, otherName: string | undefined): string => {
        if (!otherName || !element.form) {
            return "";
        }

        const prefix = element.name.substring(0, element.name.lastIndexOf(".") + 1);
        const name = otherName.indexOf("*.") === 0 ? otherName.replace("*.", prefix) : otherName;
        return element.form.querySelector<HTMLInputElement>(`[name="${CSS.escape(name)}"]`)?.value ?? "";
    };

    const isBeforeEffective = (value: string, element: HTMLInputElement, params: Record<string, string>): boolean => {
        const effective = otherValue(element, params.other);
        return isIsoDate(effective) && value <= effective;
    };

    const isBeyondHorizon = (value: string, params: Record<string, string>): boolean =>
        value !== params.sentinel && isIsoDate(params.max) && value > params.max;

    validation.addMethod(
        rule,
        (value, element, params) =>
            !isIsoDate(value) || (!isBeforeEffective(value, element, params) && !isBeyondHorizon(value, params)),
        (params, element) =>
            isBeforeEffective(element.value, element, params)
                ? params.aftermessage
                : params.maxmessage);
})();
