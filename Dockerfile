# Finance Tracker API — multi-stage build.
# Build:  docker build -t finance-tracker .
# Run:    docker run --rm -p 8080:8080 finance-tracker
# Then visit http://localhost:8080/ and http://localhost:8080/health

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files first so NuGet restore is cached between builds.
COPY FinanceTracker.sln ./
COPY src/FinanceTracker.Domain/FinanceTracker.Domain.csproj src/FinanceTracker.Domain/
COPY src/FinanceTracker.Application/FinanceTracker.Application.csproj src/FinanceTracker.Application/
COPY src/FinanceTracker.Infrastructure/FinanceTracker.Infrastructure.csproj src/FinanceTracker.Infrastructure/
COPY src/FinanceTracker.Api/FinanceTracker.Api.csproj src/FinanceTracker.Api/
COPY tests/FinanceTracker.Tests/FinanceTracker.Tests.csproj tests/FinanceTracker.Tests/
RUN dotnet restore src/FinanceTracker.Api/FinanceTracker.Api.csproj

COPY src/ src/
RUN dotnet publish src/FinanceTracker.Api/FinanceTracker.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Run as a non-root user.
RUN useradd --create-home appuser
USER appuser

COPY --from=build /app ./

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "FinanceTracker.Api.dll"]
