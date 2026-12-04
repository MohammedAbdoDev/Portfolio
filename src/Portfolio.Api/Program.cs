
using Microsoft.EntityFrameworkCore;
using Portfolio.Api.ExceptionHandling;
using Portfolio.Application.Abstractions.Persistence;
using Portfolio.Application.Features.Projects;
using Portfolio.Application.Features.Projects.Services;

using Portfolio.Infrastructure.Persistence;
using Portfolio.Infrastructure.Persistence.Repositories;

using FluentValidation;
using Portfolio.Application.Features.Projects.Validators;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();

// Application Services
builder.Services.AddScoped<ProjectService>();

builder.Services.AddScoped<
    IProjectQueryService,
    ProjectQueryService>();


builder.Services.AddValidatorsFromAssemblyContaining<
    CreateProjectRequestValidator>();

builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}


app.UseAuthorization();

app.MapControllers();

app.Run();


public partial class Program
{
}