
import { ArrowRight, ExternalLink, Code2 } from "lucide-react";
import { Link } from "react-router-dom";

import { useProjects } from "../../features/projects/hooks/useProjects";

export default function FeaturedProjects() {
    const { projects, isLoading, error } = useProjects();

    const featuredProjects = projects
        .filter((project) => project.isFeatured)
        .slice(0, 3);

    return (
        <section className="featured-section" id="projects">
            <div className="section-heading">
                <span className="section-eyebrow">MY WORK</span>

                <h2>
                    Featured <span>Projects</span>
                </h2>

                <p>
                    A selection of projects demonstrating my backend
                    development skills and engineering practices.
                </p>
            </div>

            {isLoading && (
                <div className="projects-message">
                    Loading projects...
                </div>
            )}

            {!isLoading && error && (
                <div className="projects-message projects-error">
                    Unable to load projects. Please try again later.
                </div>
            )}

            {!isLoading && !error && featuredProjects.length === 0 && (
                <div className="projects-message">
                    No featured projects available yet.
                </div>
            )}

            {!isLoading && !error && featuredProjects.length > 0 && (
                <div className="projects-grid">
                    {featuredProjects.map((project) => (
                        <article className="project-card" key={project.id}>
                            <div className="project-card-visual">
                                {project.coverImageUrl ? (
                                    <img
                                        src={project.coverImageUrl}
                                        alt={project.title}
                                        loading="lazy"
                                    />
                                ) : (
                                    <div className="project-placeholder-image">
                                        <Code2 size={42} />
                                        <span>Backend Project</span>
                                    </div>
                                )}

                                <span className="project-category">
                                    .NET / Backend
                                </span>
                            </div>

                            <div className="project-card-content">
                                <h3>{project.title}</h3>

                                <p>{project.summary}</p>

                                <div className="project-card-actions">
                                    {project.repositoryUrl && (
                                        <a
                                            href={project.repositoryUrl}
                                            target="_blank"
                                            rel="noreferrer"
                                            className="project-link"
                                        >
                                            Source Code
                                            <ExternalLink size={15} />
                                        </a>
                                    )}

                                    {project.demoUrl && (
                                        <a
                                            href={project.demoUrl}
                                            target="_blank"
                                            rel="noreferrer"
                                            className="project-link"
                                        >
                                            Live Demo
                                            <ExternalLink size={15} />
                                        </a>
                                    )}
                                </div>
                            </div>
                        </article>
                    ))}
                </div>
            )}

            <div className="projects-footer">
                <Link to="/projects" className="button-secondary">
                    View All Projects
                    <ArrowRight size={17} />
                </Link>
            </div>
        </section>
    );
}
