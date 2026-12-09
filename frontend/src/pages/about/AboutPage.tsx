
import {
    Code2,
    Database,
    Layers3,
    ShieldCheck,
    Workflow,
} from "lucide-react";

const focusAreas = [
    {
        icon: Code2,
        title: "Backend Development",
        description:
            "Building RESTful APIs and backend services using C#, ASP.NET Core, and .NET.",
    },
    {
        icon: Layers3,
        title: "Software Architecture",
        description:
            "Organizing applications with Clean Architecture, separation of concerns, and maintainable code.",
    },
    {
        icon: Database,
        title: "Database Design",
        description:
            "Working with SQL Server, Entity Framework Core, data modeling, and database migrations.",
    },
    {
        icon: ShieldCheck,
        title: "Application Security",
        description:
            "Implementing authentication, authorization, JWT, and secure API practices.",
    },
    {
        icon: Workflow,
        title: "Engineering Practices",
        description:
            "Applying testing, Git workflows, Docker, and CI/CD to improve software quality and delivery.",
    },
];

export default function AboutPage() {
    return (
        <section className="about-page">
            <header className="about-header">
                <span className="section-eyebrow">GET TO KNOW ME</span>

                <h1>
                    About <span>Me</span>
                </h1>

                <p>
                    A backend developer passionate about building reliable,
                    maintainable, and scalable software.
                </p>
            </header>

            <div className="about-introduction">
                <div className="about-section-heading">
                    <h2>Who I Am</h2>
                    <p>
                        I am a .NET Backend Developer focused on designing and
                        developing web applications and RESTful APIs using
                        modern Microsoft technologies.
                    </p>
                    <p>
                        My main interests include backend architecture, database
                        design, application security, and writing clean,
                        maintainable code.
                    </p>
                    <p>
                        I enjoy understanding problems, breaking them into
                        manageable parts, and building practical solutions
                        with attention to quality and long-term maintenance.
                    </p>
                </div>
            </div>

            <div className="about-focus">
                <div className="section-heading">
                    <span className="section-eyebrow">WHAT I DO</span>
                    <h2>
                        My <span>Focus Areas</span>
                    </h2>
                </div>

                <div className="about-focus-grid">
                    {focusAreas.map((area) => {
                        const Icon = area.icon;

                        return (
                            <article className="about-focus-card" key={area.title}>
                                <div className="about-focus-icon">
                                    <Icon size={25} />
                                </div>

                                <h3>{area.title}</h3>
                                <p>{area.description}</p>
                            </article>
                        );
                    })}
                </div>
            </div>

            <div className="about-technologies">
                <h2>My Main Technologies</h2>

                <div className="about-tech-list">
                    {[
                        "C#",
                        ".NET",
                        "ASP.NET Core",
                        "REST APIs",
                        "Entity Framework Core",
                        "SQL Server",
                        "Clean Architecture",
                        "JWT",
                        "Docker",
                        "Git",
                        "GitHub Actions",
                    ].map((technology) => (
                        <span className="about-tech-item" key={technology}>
                            {technology}
                        </span>
                    ))}
                </div>
            </div>
        </section>
    );
}
