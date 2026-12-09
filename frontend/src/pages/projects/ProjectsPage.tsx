
import { ArrowRight, Code2, ExternalLink } from "lucide-react";
import { useProjects } from "../../features/projects/hooks/useProjects";
import { Link } from "react-router-dom";


export default function ProjectsPage() {
    const { projects, isLoading, error } = useProjects();

    return (
        <section className="featured-section">
            <div className="section-heading">
                <span className="section-eyebrow">MY PORTFOLIO</span>

                <h2>
                    All <span>Projects</span>
                </h2>

                <p>
                    Explore my projects, technical solutions, and backend development
                    experience.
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

            {!isLoading && !error && projects.length === 0 && (
                <div className="projects-message">
                    No projects available yet.
                </div>
            )}

            {!isLoading && !error && projects.length > 0 && (
                <div className="projects-grid">
                    {projects.map((project) => (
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
                                <h3>
                                    <Link
                                        to={`/projects/${encodeURIComponent(project.slug)}`}
                                        className="project-title-link"
                                    >
                                        {project.title}
                                    </Link>
                                </h3>

                                <p>{project.summary}</p>

                                <div className="project-card-actions">

                                    <Link
                                        to={`/projects/${encodeURIComponent(project.slug)}`}
                                        className="project-details-link">
                                        View Details
                                        <ArrowRight size={15} />
                                    </Link>
                                    {project.repositoryUrl && (

                                        <a

                                            href={project.repositoryUrl}
                                            target="_blank"
                                            rel="noopener noreferrer"
                                        >
                                            Source Code
                                            <ExternalLink size={15} />
                                        </a>
                                    )}

                                    {project.demoUrl && (
                                        <a
                                            href={project.demoUrl}
                                            target="_blank"
                                            rel="noopener noreferrer"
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
        </section>
    );
}
