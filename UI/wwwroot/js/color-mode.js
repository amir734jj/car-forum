(() => {
    const preferences = ["system", "light", "dark"];
    const systemPreference = window.matchMedia("(prefers-color-scheme: dark)");
    let preference = "system";

    try {
        const saved = window.sessionStorage.getItem("car-forum-color-mode");
        if (saved !== null) {
            if (!preferences.includes(saved)) {
                throw new Error("The saved appearance preference is invalid.");
            }
            preference = saved;
        }
    } catch (error) {
        console.warn("Unable to load appearance preference; using the system preference.", error);
    }

    function apply(value) {
        if (!preferences.includes(value)) {
            throw new TypeError("Invalid appearance preference.");
        }

        preference = value;
        document.documentElement.dataset.bsTheme = value === "system"
            ? (systemPreference.matches ? "dark" : "light")
            : value;
    }

    apply(preference);
    systemPreference.addEventListener("change", () => {
        if (preference === "system") {
            apply(preference);
        }
    });

    function toggle() {
        const next = document.documentElement.dataset.bsTheme === "dark" ? "light" : "dark";
        apply(next);
        return next;
    }

    window.carForumColorMode = { apply, toggle };
})();
