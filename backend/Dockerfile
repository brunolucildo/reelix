# Reelix API (spec 0028). Build context: the backend/ folder.
#   docker build -t reelix-api backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Reelix.Domain/Reelix.Domain.csproj Reelix.Domain/
COPY Reelix.Application/Reelix.Application.csproj Reelix.Application/
COPY Reelix.Infrastructure/Reelix.Infrastructure.csproj Reelix.Infrastructure/
COPY Reelix.Api/Reelix.Api.csproj Reelix.Api/
RUN dotnet restore Reelix.Api/Reelix.Api.csproj
COPY Reelix.Domain/ Reelix.Domain/
COPY Reelix.Application/ Reelix.Application/
COPY Reelix.Infrastructure/ Reelix.Infrastructure/
COPY Reelix.Api/ Reelix.Api/
RUN dotnet publish Reelix.Api/Reelix.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
# The platform injects PORT; the default keeps a local `docker run` working.
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0 \
    DOTNET_EnableDiagnostics=0
# The base image ships a non-root user (app, uid 1654).
USER app
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec env ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet Reelix.Api.dll"]
