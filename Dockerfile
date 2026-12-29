# syntax=docker/dockerfile:1

# ---- Frontend build stage (Angular) ----
FROM node:24-alpine AS web
WORKDIR /web

# Copy the manifests first so `npm ci` is cached unless dependencies change
COPY SuperSaiyanEcom.Web/package.json SuperSaiyanEcom.Web/package-lock.json ./
RUN npm ci

COPY SuperSaiyanEcom.Web/ ./
RUN npx ng build --configuration production

# ---- Backend build stage ----
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy project files first so restore is cached unless dependencies change
COPY SuperSaiyanEcom.Domain/SuperSaiyanEcom.Domain.csproj SuperSaiyanEcom.Domain/
COPY SuperSaiyanEcom.Application/SuperSaiyanEcom.Application.csproj SuperSaiyanEcom.Application/
COPY SuperSaiyanEcom.Infrastructure/SuperSaiyanEcom.Infrastructure.csproj SuperSaiyanEcom.Infrastructure/
COPY SuperSaiyanEcom.Api/SuperSaiyanEcom.Api.csproj SuperSaiyanEcom.Api/
RUN dotnet restore SuperSaiyanEcom.Api/SuperSaiyanEcom.Api.csproj

# Copy the rest and publish
COPY . .
RUN dotnet publish SuperSaiyanEcom.Api/SuperSaiyanEcom.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# The API serves the SPA from wwwroot, so both share one origin (needed by the SameSite=Strict auth cookies)
COPY --from=web /web/dist/SuperSaiyanEcom.Web/browser ./wwwroot

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Run as the non-root user provided by the base image
USER $APP_UID

ENTRYPOINT ["dotnet", "SuperSaiyanEcom.Api.dll"]
