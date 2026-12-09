(() => {
    const cdnVersion = "5.3.8";

    function apply(theme) {
        const normalized = theme.trim().toLowerCase();
        if (!/^[a-z]+$/.test(normalized)) {
            throw new TypeError("Invalid site theme.");
        }

        const href = normalized === "bootstrap"
            ? `https://cdn.jsdelivr.net/npm/bootstrap@${cdnVersion}/dist/css/bootstrap.min.css`
            : `https://cdn.jsdelivr.net/npm/bootswatch@${cdnVersion}/dist/${normalized}/bootstrap.min.css`;
        document.getElementById("site-theme").href = href;
    }

    async function load() {
        const response = await fetch("/api/branding/theme", { cache: "no-store" });
        if (!response.ok) {
            throw new Error(`Unable to load the site theme (${response.status}).`);
        }
        apply(await response.text());
    }

    window.carForumTheme = { apply, load };
    load().catch(error => console.warn(error));
})();
