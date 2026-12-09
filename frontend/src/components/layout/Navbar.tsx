
import { NavLink } from "react-router-dom";
import ThemeToggle from "../common/ThemeToggle";

const navItems = [
    { label: "Home", to: "/" },
    { label: "About", to: "/about" },
    { label: "Projects", to: "/projects" },
    { label: "Contact", to: "/contact" },
];

export default function Navbar() {
    return (
        <header className="site-header">
            <nav className="navbar container">
                <NavLink to="/" className="navbar-brand">
                    <span className="brand-mark">M</span>
                    <span>Mohammed<span className="brand-accent">.</span></span>
                </NavLink>

                <div className="navbar-links">
                    {navItems.map((item) => (
                        <NavLink
                            key={item.to}
                            to={item.to}
                            end={item.to === "/"}
                            className={({ isActive }) =>
                                `nav-link ${isActive ? "active" : ""}`
                            }
                        >
                            {item.label}
                        </NavLink>
                    ))}
                </div>

                <div className="navbar-actions">
                    <ThemeToggle />
                </div>
            </nav>
        </header>
    );
}
