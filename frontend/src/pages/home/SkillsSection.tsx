
interface SkillCategory {
    title: string;
    description: string;
    skills: string[];
}

const skillCategories: SkillCategory[] = [
    {
        title: "Backend Development",
        description: "Building secure and scalable server-side applications.",
        skills: [
            "C#",
            ".NET 10",
            "ASP.NET Core",
            "Web API",
            "REST APIs",
            "Entity Framework Core",
            "LINQ",
            "JWT Authentication",
        ],
    },
    {
        title: "Database & Data Access",
        description: "Designing and managing relational data solutions.",
        skills: [
            "SQL Server",
            "T-SQL",
            "Entity Framework",
            "Database Design",
            "Migrations",
            "Repository Pattern",
        ],
    },
    {
        title: "Architecture & Tools",
        description: "Writing maintainable code and delivering reliable software.",
        skills: [
            "Clean Architecture",
            "CQRS",
            "Design Patterns",
            "Dependency Injection",
            "Unit Testing",
            "Integration Testing",
            "Git",
            "Docker",
            "GitHub Actions",
        ],
    },
];

export default function SkillsSection() {
    return (
        <section className="skills-section" id="skills">
            <div className="section-heading">
                <span className="section-eyebrow">MY EXPERTISE</span>
                <h2>
                    Skills & <span>Technologies</span>
                </h2>
                <p>
                    Technologies and engineering practices I use to build
                    reliable, maintainable, and scalable applications.
                </p>
            </div>

            <div className="skills-grid">
                {skillCategories.map((category, index) => (
                    <article className="skill-card" key={category.title}>
                        <div className="skill-card-number">
                            {String(index + 1).padStart(2, "0")}
                        </div>

                        <h3>{category.title}</h3>

                        <p className="skill-card-description">
                            {category.description}
                        </p>

                        <div className="skill-tags">
                            {category.skills.map((skill) => (
                                <span className="skill-tag" key={skill}>
                                    {skill}
                                </span>
                            ))}
                        </div>
                    </article>
                ))}
            </div>
        </section>
    );
}
