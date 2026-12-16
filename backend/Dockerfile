# syntax=docker/dockerfile:1
# Build context is the repository root so the shared .editorconfig applies to the build.

FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY .editorconfig ./
COPY backend/global.json backend/Directory.Build.props backend/Directory.Packages.props backend/
COPY backend/src/BlogManager.Domain/BlogManager.Domain.csproj backend/src/BlogManager.Domain/
COPY backend/src/BlogManager.Application/BlogManager.Application.csproj backend/src/BlogManager.Application/
COPY backend/src/BlogManager.Infrastructure/BlogManager.Infrastructure.csproj backend/src/BlogManager.Infrastructure/
COPY backend/src/BlogManager.Api/BlogManager.Api.csproj backend/src/BlogManager.Api/
RUN dotnet restore backend/src/BlogManager.Api/BlogManager.Api.csproj
COPY backend/src backend/src
RUN dotnet publish backend/src/BlogManager.Api/BlogManager.Api.csproj -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
RUN apk add --no-cache icu-libs icu-data-full krb5-libs
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ASPNETCORE_HTTP_PORTS=8080
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=5 \
  CMD wget -qO- http://127.0.0.1:8080/health/live >/dev/null || exit 1
ENTRYPOINT ["dotnet", "BlogManager.Api.dll"]
