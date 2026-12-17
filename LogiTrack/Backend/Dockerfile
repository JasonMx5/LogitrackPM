FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

ENV Jwt__Key=build-only-placeholder-key-that-is-at-least-32-bytes
ENV Jwt__Issuer=LogiTrack
ENV Jwt__Audience=LogiTrackClients

COPY . .
RUN set -eu; \
    PROJECT="$(find /src -name LogiTrack.csproj -print -quit)"; \
    if [ -z "$PROJECT" ]; then \
        echo "LogiTrack.csproj was not found in the Docker build context." >&2; \
        exit 1; \
    fi; \
    dotnet restore "$PROJECT" --runtime linux-x64; \
    dotnet publish "$PROJECT" --configuration Release --no-restore --output /app/publish; \
    dotnet tool install --tool-path /tools dotnet-ef --version 10.0.16; \
    /tools/dotnet-ef migrations bundle \
        --project "$PROJECT" \
        --configuration Release \
        --self-contained \
        --runtime linux-x64 \
        --output /app/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
COPY --from=build /app/efbundle .

EXPOSE 10000
ENTRYPOINT ["sh", "-c", "set -eu; test -n \"${LOGITRACK_CONNECTION_STRING:-}\"; ./efbundle --connection \"$LOGITRACK_CONNECTION_STRING\"; exec dotnet LogiTrack.dll"]
