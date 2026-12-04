namespace Portfolio.Application.Exceptions;

public sealed class ProjectSlugAlreadyExistsException : Exception
{
    public ProjectSlugAlreadyExistsException(string slug)
        : base($"A project with slug '{slug}' already exists.")
    {
    }
}