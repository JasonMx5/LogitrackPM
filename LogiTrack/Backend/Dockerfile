FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN set -eu; \
    PROJECT="$(find /src -name LogiTrack.csproj -print -quit)"; \
    if [ -z "$PROJECT" ]; then \
        echo "LogiTrack.csproj was not found in the Docker build context." >&2; \
        exit 1; \
    fi; \
    dotnet restore "$PROJECT" --runtime linux-x64; \
    dotnet publish "$PROJECT" --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 10000
ENTRYPOINT ["sh", "-c", "set -eu; dotnet LogiTrack.dll --migrate-only; exec dotnet LogiTrack.dll"]
