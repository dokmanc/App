/**
 * Minimal Bootstrap modal API used by the Rates page scripts.
 */
declare const bootstrap: {
    Modal: {
        /**
         * Returns the modal instance for an element, creating one when needed.
         * @param element Modal root element.
         */
        getOrCreateInstance(element: Element): {
            /** Shows the modal. */
            show(): void;
        };
    };
};
