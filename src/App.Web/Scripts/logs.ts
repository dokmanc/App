/**
 * Logs page behavior: open panels that contain a search hit, and wire the
 * expand-all and collapse-all buttons.
 */
document.addEventListener("DOMContentLoaded", () => {
    bindLogPanels();
});

/**
 * Opens log panels that contain a search hit and binds the expand and collapse
 * buttons when both are present.
 */
function bindLogPanels(): void {
    document.querySelectorAll<HTMLDetailsElement>("details:has(.log-search-hit)").forEach((panel) => {
        panel.open = true;
    });

    const expand = document.getElementById("expand-all-panels");
    const collapse = document.getElementById("collapse-all-panels");

    if (!(expand instanceof HTMLButtonElement) || !(collapse instanceof HTMLButtonElement)) {
        return;
    }

    /**
     * Opens or closes every details panel on the page.
     * @param open `true` to expand every panel, `false` to collapse them.
     */
    const setOpen = (open: boolean) => {
        document.querySelectorAll<HTMLDetailsElement>("details").forEach((panel) => {
            panel.open = open;
        });
    };

    expand.addEventListener("click", () => setOpen(true));
    collapse.addEventListener("click", () => setOpen(false));
}
