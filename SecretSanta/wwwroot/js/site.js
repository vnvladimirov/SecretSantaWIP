document.addEventListener("DOMContentLoaded", () => {

    const root = document.documentElement;

    const themeOptions = document.querySelectorAll(
        ".santa-theme-option"
    );

    const modeToggle = document.getElementById("modeToggle");
    const modeIcon = document.getElementById("modeIcon");

    function setTheme(theme) {

        root.dataset.theme = theme;

        try {
            localStorage.setItem("santa-theme", theme);
        }
        catch {
        }
        
        themeOptions.forEach(option => {

            const isSelected =
                option.dataset.themeValue === theme;

            option.setAttribute("aria-pressed", isSelected);
        });
    }

    function setMode(mode) {

        root.dataset.mode = mode;

        try {
            localStorage.setItem("santa-mode", mode);
        }
        catch {
        }

        const isDark = mode === "dark";

        if (modeToggle && modeIcon) {

            modeIcon.className = isDark
                ? "bi bi-sun-fill"
                : "bi bi-moon-stars-fill";

            modeToggle.setAttribute("aria-pressed", isDark);

            modeToggle.title = isDark
                ? "Switch to light mode"
                : "Switch to dark mode";
        }
    }

    themeOptions.forEach(option => {

        option.addEventListener("click", () => {

            const selectedTheme = option.dataset.themeValue;

            setTheme(selectedTheme);
        });
    });

    if (modeToggle) {

        modeToggle.addEventListener("click", () => {

            const currentMode = root.dataset.mode;

            const newMode = currentMode === "dark"
                ? "light"
                : "dark";

            setMode(newMode);
        });
    }   
    setTheme(root.dataset.theme || "christmas");
    setMode(root.dataset.mode || "light");
});

document.addEventListener("DOMContentLoaded", () => {

    const passwordToggles = document.querySelectorAll(
        ".santa-password-toggle"
    );

    passwordToggles.forEach(toggle => {

        toggle.addEventListener("click", () => {

            const targetId = toggle.dataset.passwordTarget;
            const input = document.getElementById(targetId);
            const icon = toggle.querySelector("i");

            if (!input || !icon) {
                return;
            }

            const showPassword = input.type === "password";

            input.type = showPassword ? "text" : "password";

            icon.className = showPassword
                ? "bi bi-eye-slash"
                : "bi bi-eye";

            toggle.setAttribute("aria-pressed", showPassword);

        });

    });

});
