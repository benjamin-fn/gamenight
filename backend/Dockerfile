# Built with the repository root as context, because the API embeds the SQL files from /database.

# --- Build stage: the full SDK, used only to compile ---
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Restore in its own layer. Docker reuses it until the project file changes, so a normal code change does
# not download every NuGet package again.
COPY backend/src/GameNight.Api/GameNight.Api.csproj backend/src/GameNight.Api/
RUN dotnet restore backend/src/GameNight.Api

COPY database database
COPY backend/src backend/src
RUN dotnet publish backend/src/GameNight.Api --no-restore -c Release -o /app

# --- Runtime stage: no SDK and no source code, so the image is smaller and has less to attack ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app

# Alpine has no time zone database, and "king of the month" needs to know when the month starts locally.
RUN apk add --no-cache tzdata

COPY --from=build /app .

# The base image has an unprivileged user. If the app is ever compromised, the attacker is not root.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "GameNight.Api.dll"]
