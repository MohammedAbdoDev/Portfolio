# Mohammed Abdo | Full-Stack Portfolio

A full-stack developer portfolio built with ASP.NET Core Web API, React, TypeScript, and SQL Server.

The project demonstrates backend engineering practices, clean architecture, secure authentication, API integration, automated testing, and containerized deployment.

## Tech Stack

### Backend
- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- JWT Authentication
- Refresh Token Rotation
- FluentValidation
- Clean Architecture

### Frontend
- React 19
- TypeScript
- Vite
- React Router
- Lucide React
- Oxlint

### Infrastructure & DevOps
- Docker
- Docker Compose
- GitHub Actions
- GitHub Container Registry (GHCR)

## Architecture

The backend follows Clean Architecture principles:

```text
src/
├── Portfolio.Api/
├── Portfolio.Application/
├── Portfolio.Domain/
└── Portfolio.Infrastructure/

tests/
├── Portfolio.Tests/
└── Portfolio.IntegrationTests/

frontend/
```

Responsibilities:

- **Domain:** Core entities and business rules.
- **Application:** Use cases, abstractions, DTOs, and validation.
- **Infrastructure:** Database access, repositories, and identity implementation.
- **API:** HTTP endpoints, authentication, authorization, and application configuration.
- **Tests:** Unit and integration tests.
- **Frontend:** React application and API integration.

## Features

### Backend
- RESTful API for portfolio projects.
- Public project listing and project details.
- Administrative project management.
- Contact message submission.
- Administrative contact message management.
- ASP.NET Core Identity authentication.
- JWT access tokens.
- Refresh token rotation.
- Role-based authorization.
- Refresh token cleanup service.
- Request validation.
- Contact endpoint rate limiting.
- CSRF protection for authentication flows.
- Entity Framework Core migrations.

### Frontend
- Responsive portfolio interface.
- Home page with hero, skills, and featured projects.
- About page.
- Projects listing and project details.
- Contact form integrated with the API.
- Light and dark themes.
- Authentication context and session restoration.
- Shared API client with automatic access token refresh.

## Getting Started

### Prerequisites

- .NET 10 SDK
- Node.js and npm
- SQL Server or SQL Server LocalDB
- Visual Studio or another compatible IDE

### 1. Clone the repository

```bash
git clone https://github.com/MohammedAbdoDev/Portfolio.git
cd Portfolio
```

### 2. Configure the Backend

Configure the following settings for the Development environment:

- `ConnectionStrings:DefaultConnection`
- `Jwt:Issuer`
- `Jwt:Audience`
- `Jwt:SigningKey`
- `Cors:AllowedOrigins`

For local development, use .NET User Secrets to store sensitive settings:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_CONNECTION_STRING" --project src/Portfolio.Api

dotnet user-secrets set "Jwt:Issuer" "Portfolio.Api" --project src/Portfolio.Api

dotnet user-secrets set "Jwt:Audience" "Portfolio.Client" --project src/Portfolio.Api

dotnet user-secrets set "Jwt:SigningKey" "YOUR_BASE64_SIGNING_KEY" --project src/Portfolio.Api
```

Generate a suitable Base64 signing key with:

```bash
openssl rand -base64 64
```

The decoded signing key must contain at least 32 bytes.

Configure the allowed frontend origin in `appsettings.Development.json` or your development configuration:

```json
{
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:5173"
    ]
  }
}
```

### 3. Apply Database Migrations

```bash
dotnet ef database update \
  --project src/Portfolio.Infrastructure \
  --startup-project src/Portfolio.Api \
  --context ApplicationDbContext
```

If the EF Core CLI is not installed:

```bash
dotnet tool install --global dotnet-ef --version 10.0.15
```

### 4. Run the Backend

```bash
dotnet run --project src/Portfolio.Api
```

The configured development URLs are:

- HTTP: `http://localhost:5046`
- HTTPS: `https://localhost:7263`

### 5. Configure and Run the Frontend

Create or update `frontend/.env.development`:

```env
VITE_API_BASE_URL=http://localhost:5046
```

Install dependencies and start the development server:

```bash
cd frontend
npm install
npm run dev
```

The frontend development server is available at:

`http://localhost:5173`

## Testing

Run all backend tests:

```bash
dotnet test Portfolio.sln
```

Build the backend in Release mode:

```bash
dotnet build Portfolio.sln --configuration Release
```

Run frontend linting:

```bash
cd frontend
npm run lint
```

Build the frontend for production:

```bash
npm run build
```

## Docker Deployment

The repository includes:

- `Dockerfile` for building the API image.
- `compose.yaml` for running the application services.
- SQL Server 2025 Express.
- A dedicated EF Core migration service.
- Persistent SQL Server storage.
- Persistent ASP.NET Core Data Protection keys.

### Configure environment variables

Create the root `.env` file from the example:

```bash
cp .env.example .env
```

Set the required values:

| Variable | Description |
|---|---|
| `MSSQL_SA_PASSWORD` | SQL Server administrator password |
| `JWT_ISSUER` | JWT issuer |
| `JWT_AUDIENCE` | JWT audience |
| `JWT_SIGNING_KEY` | Base64 JWT signing key |
| `CORS_ALLOWED_ORIGIN` | Allowed frontend origin |

Use strong passwords and keep `.env` out of version control.

### Start the services

```bash
docker compose up -d
```

Docker Compose pulls the API image from GitHub Container Registry.

The API is exposed locally at:

`http://localhost:8080`

The SQL Server port is bound to localhost for local access.

To inspect service status:

```bash
docker compose ps
```

To view logs:

```bash
docker compose logs -f api
```

To stop the services:

```bash
docker compose down
```

Persistent database and Data Protection data are stored in Docker volumes. Do not remove those volumes unless you intend to delete their data.

## CI/CD

GitHub Actions runs the following workflow:

1. Restore .NET dependencies.
2. Build the solution in Release configuration.
3. Run backend tests.
4. Build and publish the Docker image to GHCR after a successful push to `main`.

The workflow is defined in:

`.github/workflows/ci.yml`

## Security Notes

- Never commit passwords, signing keys, or production connection strings.
- Use User Secrets for local development secrets.
- Use environment variables or a secure secrets manager in production.
- The JWT signing key must be valid Base64 and contain at least 32 decoded bytes.
- Configure CORS with trusted frontend origins.
- Use HTTPS in production.

## License

This project is a personal portfolio. All rights reserved unless otherwise specified.
