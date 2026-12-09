import { Moon, Sun } from "lucide-react";
import { useTheme } from "../../app/useTheme";

export default function ThemeToggle() {
    const { theme, toggleTheme } = useTheme();

    const isDark = theme === "dark";

    return (
        <button
            type="button"
            className="theme-toggle"
            onClick={toggleTheme}
            aria-label={
                isDark ? "Switch to light theme" : "Switch to dark theme"
            }
            aria-pressed={isDark}
            title={isDark ? "Light mode" : "Dark mode"}
        >
            {isDark ? (
                <Sun size={20} />
            ) : (
                <Moon size={20} />
            )}
        </button>
    );
}