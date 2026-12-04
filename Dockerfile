FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TaskManagement.slnx ./
COPY src/TaskManagement.Domain/TaskManagement.Domain.csproj src/TaskManagement.Domain/
COPY src/TaskManagement.Application/TaskManagement.Application.csproj src/TaskManagement.Application/
COPY src/TaskManagement.Infrastructure/TaskManagement.Infrastructure.csproj src/TaskManagement.Infrastructure/
COPY src/TaskManagement.Api/TaskManagement.Api.csproj src/TaskManagement.Api/
COPY tests/TaskManagement.UnitTests/TaskManagement.UnitTests.csproj tests/TaskManagement.UnitTests/
COPY tests/TaskManagement.IntegrationTests/TaskManagement.IntegrationTests.csproj tests/TaskManagement.IntegrationTests/

RUN dotnet restore src/TaskManagement.Api/TaskManagement.Api.csproj

COPY src/ ./src/
COPY sql/ ./sql/

RUN dotnet publish src/TaskManagement.Api/TaskManagement.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN mkdir -p /app/data /app/sql

COPY --from=build /app/publish .
COPY --from=build /src/sql/ ./sql/

ENV ASPNETCORE_URLS=http://+:5080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ConnectionStrings__Default="Data Source=/app/data/taskmanagement.db"
ENV Sql__SchemaPath=/app/sql/schema.sql
ENV Sql__SeedPath=/app/sql/seed.sql

EXPOSE 5080
VOLUME ["/app/data"]

ENTRYPOINT ["dotnet", "TaskManagement.Api.dll"]
