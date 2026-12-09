
import {
    BrowserRouter,
    Route,
    Routes,
} from "react-router-dom";

import Navbar from "./components/layout/Navbar";
import HomePage from "./pages/home/HomePage";
import ProjectsPage from "./pages/projects/ProjectsPage";
import ProjectDetailsPage from "./pages/projects/ProjectDetailsPage";
import AboutPage from "./pages/about/AboutPage";
import ContactPage from "./pages/contact/ContactPage";

interface PlaceholderPageProps {
    title: string;
    description: string;
}

function PlaceholderPage({
    title,
    description,
}: PlaceholderPageProps) {
    return (
        <section className="page-placeholder">
            <span className="page-eyebrow">PORTFOLIO</span>
            <h1>{title}</h1>
            <p>{description}</p>
        </section>
    );
}

function NotFoundPage() {
    return (
        <PlaceholderPage
            title="Page Not Found"
            description="The page you are looking for does not exist."
        />
    );
}

export default function App() {
    return (
        <BrowserRouter>
            <Navbar />

            <main className="container page-content">
                <Routes>
                    
                    <Route path="/" element={<HomePage />} />

                    <Route path="/about" element={<AboutPage />} />

                    <Route path="/projects" element={<ProjectsPage />} />

                    <Route path="/projects/:slug" element={<ProjectDetailsPage />} />

                    <Route path="/contact" element={<ContactPage />} />

                    <Route path="*" element={<NotFoundPage />} />
                </Routes>
            </main>
        </BrowserRouter>
    );
}
