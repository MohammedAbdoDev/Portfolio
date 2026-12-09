
import { useEffect, useState } from "react";
import { ArrowLeft, Code2, ExternalLink } from "lucide-react";
import { Link, useParams } from "react-router-dom";

import type { Project } from "../../features/projects/types/project";
import { projectService } from "../../features/projects/services/projectService";

export default function ProjectDetailsPage() {
    const { slug } = useParams<{ slug: string }>();

    const [project, setProject] = useState<Project | null>(null);
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState(false);

    useEffect(() => {
        let isActive = true;

        async function loadProject() {
            if (!slug) {
                setError(true);
                setIsLoading(false);
                return;
            }

            try {
                setIsLoading(true);
                setError(false);

                const result = await projectService.getBySlug(slug);

                if (isActive) {
                    setProject(result);
                }
            } catch {
                if (isActive) {
                    setError(true);
                    setProject(null);
                }
            } finally {
                if (isActive) {
                    setIsLoading(false);
                }
            }
        }

        void loadProject();

        return () => {
            isActive = false;
        };
    }, [slug]);

    if (isLoading) {
        return (
            <div className="projects-message">
                Loading project details...
            </div>
        );
    }

    if (error || !project) {
        return (
            <section className="featured-section">
                <div className="projects-message">
                    <h2>Project Not Found</h2>
                    <p>The requested project could not be found.</p>
                    <Link to="/projects" className="button-secondary">
                        <ArrowLeft size={17} />
                        Back to Projects
                    </Link>
                </div>
            </section>
        );
    }

    return (
        <section className="featured-section">
            <div className="project-details">
                <Link to="/projects" className="button-secondary">
                    <ArrowLeft size={17} />
                    Back to Projects
                </Link>

                <div className="section-heading">
                    <span className="section-eyebrow">PROJECT DETAILS</span>
                    <h1>{project.title}</h1>
                    <p>{project.summary}</p>
                </div>

                {project.coverImageUrl ? (
                    <img
                        className="project-details-image"
                        src={project.coverImageUrl}
                        alt={project.title}
                    />
                ) : (
                    <div className="project-details-placeholder">
                        <Code2 size={56} />
                        <span>Backend Project</span>
                    </div>
                )}

                <div className="project-details-content">
                    <h2>About This Project</h2>
                    <p className="project-description">
                        {project.description}
                    </p>

                    <div className="project-card-actions">
                        {project.repositoryUrl && (
                            <a
                                href={project.repositoryUrl}
                                target="_blank"
                                rel="noopener noreferrer"
                            >
                                Source Code
                                <ExternalLink size={16} />
                            </a>
                        )}

                        {project.demoUrl && (
                            <a
                                href={project.demoUrl}
                                target="_blank"
                                rel="noopener noreferrer"
                            >
                                Live Demo
                                <ExternalLink size={16} />
                            </a>
                        )}
                    </div>
                </div>
            </div>
        </section>
    );
}
