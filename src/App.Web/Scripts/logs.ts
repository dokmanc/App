document.addEventListener("DOMContentLoaded", () => {
    bindLogPanels();
});

function bindLogPanels(): void {
    const expand = document.getElementById("expand-all-panels");
    const collapse = document.getElementById("collapse-all-panels");

    if (!(expand instanceof HTMLButtonElement) || !(collapse instanceof HTMLButtonElement)) {
        return;
    }

    const setOpen = (open: boolean) => {
        document.querySelectorAll<HTMLDetailsElement>("details").forEach((panel) => {
            panel.open = open;
        });
    };

    expand.addEventListener("click", () => setOpen(true));
    collapse.addEventListener("click", () => setOpen(false));
}
