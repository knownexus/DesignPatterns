# ─────────────────────────────────────────────────────────────────────────────
# Stage 1: Build the React frontend
# ─────────────────────────────────────────────────────────────────────────────
FROM node:20-alpine AS frontend-build

WORKDIR /app/frontend

COPY frontend/package*.json ./
RUN npm ci

COPY frontend/ ./
# Build outputs to src/DesignPatterns.Web/wwwroot
RUN npm run build


# ─────────────────────────────────────────────────────────────────────────────
# Stage 2: Build the .NET backend
# ─────────────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS backend-build

WORKDIR /app

# Copy solution and project files first (layer caching for NuGet restore)
COPY src/DesignPatterns.sln                                              ./src/
COPY src/DesignPatterns.Domain/DesignPatterns.Domain.csproj             ./src/DesignPatterns.Domain/
COPY src/DesignPatterns.Application/DesignPatterns.Application.csproj   ./src/DesignPatterns.Application/
COPY src/DesignPatterns.Infrastructure/DesignPatterns.Infrastructure.csproj ./src/DesignPatterns.Infrastructure/
COPY src/DesignPatterns.Web/DesignPatterns.Web.csproj                   ./src/DesignPatterns.Web/

RUN dotnet restore ./src/DesignPatterns.sln

# Copy source
COPY src/ ./src/

# Copy frontend build output (wwwroot)
COPY --from=frontend-build /app/src/DesignPatterns.Web/wwwroot ./src/DesignPatterns.Web/wwwroot

# Publish
RUN dotnet publish ./src/DesignPatterns.Web/DesignPatterns.Web.csproj \
    -c Release \
    -o /app/publish \
    --no-restore


# ─────────────────────────────────────────────────────────────────────────────
# Stage 3: Runtime image
# ─────────────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime

WORKDIR /app

# Copy published app
COPY --from=backend-build /app/publish .

# Copy content directory (the pattern data — no hardcoded text)
# This can alternatively be mounted as a volume for easy updates without rebuild
COPY content/ ./content/

# The SQLite database is stored in /data — mount this as a volume for persistence
ENV Database__Path=/data/patterns.db
ENV Content__Path=/app/content
ENV ASPNETCORE_URLS=http://+:8080

VOLUME ["/data"]
EXPOSE 8080

ENTRYPOINT ["dotnet", "DesignPatterns.Web.dll"]
