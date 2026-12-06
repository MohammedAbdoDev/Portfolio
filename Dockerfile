# =====================================================
# Build Stage
# =====================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy source code
COPY . .

# Restore dependencies
RUN dotnet restore Portfolio.sln

# Publish API
RUN dotnet publish src/Portfolio.Api/Portfolio.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# Install EF Core CLI
RUN dotnet tool install --global dotnet-ef --version 10.0.15

ENV PATH="${PATH}:/root/.dotnet/tools"

# Generate self-contained Linux migration bundle
RUN ConnectionStrings__DefaultConnection="Server=localhost;Database=PortfolioDb;Integrated Security=True;TrustServerCertificate=True;" \
    dotnet ef migrations bundle \
    --project src/Portfolio.Infrastructure/Portfolio.Infrastructure.csproj \
    --startup-project src/Portfolio.Api/Portfolio.Api.csproj \
    --context ApplicationDbContext \
    --configuration Release \
    --self-contained \
    --target-runtime linux-x64 \
    --output /app/efbundle


# =====================================================
# Runtime Stage
# =====================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Copy published API
COPY --from=build /app/publish .

# Copy migration bundle
COPY --from=build /app/efbundle ./efbundle

# Configure runtime
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Prepare persistent Data Protection directory
RUN chmod +x /app/efbundle \
    && mkdir -p /var/lib/portfolio/data-protection-keys \
    && chown -R $APP_UID:$APP_UID /app /var/lib/portfolio

# Run as non-root user
USER $APP_UID

ENTRYPOINT ["dotnet", "Portfolio.Api.dll"]
