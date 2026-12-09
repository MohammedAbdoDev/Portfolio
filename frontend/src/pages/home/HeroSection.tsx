
import { ArrowDown, ArrowRight, Code2 } from "lucide-react";
import { Link } from "react-router-dom";

export default function HeroSection() {
    return (
        <section className="hero-section">
            <div className="hero-content">
                <div className="hero-badge">
                    <span className="hero-status-dot" />
                    .NET Backend Developer
                </div>

                <h1>
                    Building reliable
                    <span className="hero-highlight"> Backend Systems</span>
                    <br />
                    for real-world applications.
                </h1>

                <p className="hero-description">
                    I build scalable and maintainable web applications using
                    ASP.NET Core, REST APIs, Entity Framework Core, and SQL Server.
                    Focused on clean architecture, secure APIs, and quality code.
                </p>

                <div className="hero-actions">
                    <Link to="/projects" className="button-primary">
                        Explore My Work
                        <ArrowRight size={18} />
                    </Link>

                    <Link to="/contact" className="button-secondary">
                        Contact Me
                    </Link>
                </div>

                <div className="hero-socials">
                    <a
                        href="https://github.com/MohammedAbdoDev"
                        target="_blank"
                        rel="noreferrer"
                        aria-label="GitHub profile"
                    >
                        <Code2 size={19} />
                        <span>GitHub</span>
                    </a>

                    <span className="hero-social-divider" />

                    <span className="hero-specialty">
                        <Code2 size={18} />
                        Backend Development
                    </span>
                </div>
            </div>

            <div className="hero-visual">
                <div className="hero-glow" />

                <div className="code-card">
                    <div className="code-card-header">
                        <div className="code-window-dots">
                            <span />
                            <span />
                            <span />
                        </div>
                        <span>Portfolio.Api</span>
                    </div>

                    <div className="code-card-body">
                        <div className="code-line">
                            <span className="code-number">01</span>
                            <span className="code-purple">public class</span>
                            <span className="code-blue"> ApiService</span>
                        </div>

                        <div className="code-line">
                            <span className="code-number">02</span>
                            <span className="code-muted">{"{"}</span>
                        </div>

                        <div className="code-line code-indent">
                            <span className="code-number">03</span>
                            <span className="code-purple">public async Task</span>
                            <span className="code-muted">{"<"}</span>
                            <span className="code-blue">Result</span>
                            <span className="code-muted">{">"}</span>
                        </div>

                        <div className="code-line code-indent">
                            <span className="code-number">04</span>
                            <span className="code-yellow">ExecuteAsync</span>
                            <span className="code-muted">()</span>
                        </div>

                        <div className="code-line code-indent">
                            <span className="code-number">05</span>
                            <span className="code-muted">{"{"}</span>
                        </div>

                        <div className="code-line code-indent code-deeper">
                            <span className="code-number">06</span>
                            <span className="code-purple">return await</span>
                        </div>

                        <div className="code-line code-indent code-deeper">
                            <span className="code-number">07</span>
                            <span className="code-green">BuildReliableSystems</span>
                            <span className="code-muted">();</span>
                        </div>

                        <div className="code-line code-indent">
                            <span className="code-number">08</span>
                            <span className="code-muted">{"}"}</span>
                        </div>

                        <div className="code-line">
                            <span className="code-number">09</span>
                            <span className="code-muted">{"}"}</span>
                        </div>
                    </div>

                    <div className="code-card-footer">
                        <span className="code-footer-indicator" />
                        Clean Code · Secure APIs · Scalable Systems
                    </div>
                </div>

                <div className="hero-tech-tag hero-tech-dotnet">
                    <span className="tech-tag-icon">.NET</span>
                    ASP.NET Core
                </div>

                <div className="hero-tech-tag hero-tech-sql">
                    <span className="tech-tag-icon">SQL</span>
                    SQL Server
                </div>
            </div>

            <a href="#skills" className="hero-scroll">
                <ArrowDown size={16} />
                <span>Scroll to explore</span>
            </a>
        </section>
    );
}
