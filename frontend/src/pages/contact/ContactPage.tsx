
import { useState, type ChangeEvent, type FormEvent } from "react";
import {
    Mail,
    Code2,
    Users,
    Send,
    MessageSquare,
} from "lucide-react";
import { contactService } from "./services/contactService";

export default function ContactPage() {
    const [form, setForm] = useState({
        name: "",
        email: "",
        subject: "",
        message: "",
    });

    const [isSubmitting, setIsSubmitting] = useState(false);
    const [successMessage, setSuccessMessage] = useState("");
    const [errorMessage, setErrorMessage] = useState("");

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (isSubmitting) {
            return;
        }

        setIsSubmitting(true);
        setSuccessMessage("");
        setErrorMessage("");

        try {
            const response = await contactService.createMessage(form);

            setSuccessMessage(response.message);

            setForm({
                name: "",
                email: "",
                subject: "",
                message: "",
            });
        } catch (error) {
            setErrorMessage(
                error instanceof Error
                    ? error.message
                    : "Something went wrong. Please try again.",
            );
        } finally {
            setIsSubmitting(false);
        }
    }

    function handleChange(
        event: ChangeEvent<HTMLInputElement | HTMLTextAreaElement>,
    ) {
        const { name, value } = event.target;

        setForm((current) => ({
            ...current,
            [name]: value,
        }));

        setSuccessMessage("");
        setErrorMessage("");
    }

    return (
        <section className="contact-page">
            <header className="contact-header">
                <span className="section-eyebrow">GET IN TOUCH</span>

                <h1>
                    Let's <span>Connect</span>
                </h1>

                <p>
                    Have a project idea, a question, or an opportunity?
                    I'd be happy to hear from you.
                </p>
            </header>

            <div className="contact-layout">
                <div className="contact-information">
                    <h2>Let's Talk</h2>

                    <p>
                        Feel free to reach out if you want to discuss backend
                        development, software engineering, or potential
                        collaboration.
                    </p>

                    <div className="contact-method">
                        <div className="contact-method-icon">
                            <Mail size={22} />
                        </div>

                        <div>
                            <h3>Email</h3>
                            <p>Contact me through the form</p>
                        </div>
                    </div>

                    <div className="contact-method">
                        <div className="contact-method-icon">
                            <MessageSquare size={22} />
                        </div>

                        <div>
                            <h3>Availability</h3>
                            <p>Open to professional opportunities</p>
                        </div>
                    </div>

                    <div className="contact-socials">
                        <a
                            href="https://github.com/MohammedAbdoDev"
                            target="_blank"
                            rel="noopener noreferrer"
                            aria-label="GitHub"
                        >
                            <Code2 size={21} />
                        </a>

                        <a
                            href="https://www.linkedin.com/"
                            target="_blank"
                            rel="noopener noreferrer"
                            aria-label="LinkedIn"
                        >
                            <Users size={21} />
                        </a>
                    </div>
                </div>

                <form className="contact-form" onSubmit={handleSubmit}>
                    <div className="contact-form-row">
                        <div className="contact-field">
                            <label htmlFor="contact-name">Your Name</label>
                            <input
                                id="contact-name"
                                name="name"
                                value={form.name}
                                onChange={handleChange}
                                placeholder="Enter your name"
                                required
                                maxLength={100}
                                disabled={isSubmitting}
                            />
                        </div>

                        <div className="contact-field">
                            <label htmlFor="contact-email">Your Email</label>
                            <input
                                id="contact-email"
                                name="email"
                                type="email"
                                value={form.email}
                                onChange={handleChange}
                                placeholder="name@example.com"
                                required
                                maxLength={254}
                                disabled={isSubmitting}
                            />
                        </div>
                    </div>

                    <div className="contact-field">
                        <label htmlFor="contact-subject">Subject</label>
                        <input
                            id="contact-subject"
                            name="subject"
                            value={form.subject}
                            onChange={handleChange}
                            placeholder="What is this about?"
                            required
                            maxLength={150}
                            disabled={isSubmitting}
                        />
                    </div>

                    <div className="contact-field">
                        <label htmlFor="contact-message">Message</label>
                        <textarea
                            id="contact-message"
                            name="message"
                            value={form.message}
                            onChange={handleChange}
                            placeholder="Write your message here..."
                            rows={6}
                            required
                            maxLength={5000}
                            disabled={isSubmitting}
                        />
                    </div>

                    {successMessage && (
                        <p className="contact-success" role="status">
                            {successMessage}
                        </p>
                    )}

                    {errorMessage && (
                        <p className="contact-error" role="alert">
                            {errorMessage}
                        </p>
                    )}

                    <button
                        type="submit"
                        className="contact-submit"
                        disabled={isSubmitting}
                    >
                        {isSubmitting ? "Sending..." : "Send Message"}
                        <Send size={17} />
                    </button>
                </form>
            </div>
        </section>
    );
}
