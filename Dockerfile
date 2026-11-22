# Builds and runs the ArchViz API in a container.
# Secrets are not baked in: pass them as environment variables, for example
#   ConnectionStrings__ArchViz, Jwt__Key, ConnectionStrings__Redis (optional).
# Uploaded files live in /data/files; mount a volume there so they survive restarts.

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ArchViz.Api.slnx ./
COPY ArchViz.Api/ArchViz.Api.csproj ArchViz.Api/
COPY ArchViz.Application/ArchViz.Application.csproj ArchViz.Application/
COPY ArchViz.Domain/ArchViz.Domain.csproj ArchViz.Domain/
COPY ArchViz.Infrastructure/ArchViz.Infrastructure.csproj ArchViz.Infrastructure/
RUN dotnet restore ArchViz.Api/ArchViz.Api.csproj

COPY ArchViz.Api/ ArchViz.Api/
COPY ArchViz.Application/ ArchViz.Application/
COPY ArchViz.Domain/ ArchViz.Domain/
COPY ArchViz.Infrastructure/ ArchViz.Infrastructure/
RUN dotnet publish ArchViz.Api/ArchViz.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    Storage__RootPath=/data/files

RUN mkdir -p /data/files && chown -R app:app /data
USER app

COPY --from=build /app .
EXPOSE 8080
VOLUME ["/data/files"]

# Probe GET /health from the orchestrator (Docker Compose, Kubernetes); the base image has no curl.

ENTRYPOINT ["dotnet", "ArchViz.Api.dll"]
