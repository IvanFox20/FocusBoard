# ── Стадия 1: build ──────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Сначала только csproj — restore кэшируется отдельно
COPY FocusBoard.Server.csproj ./
RUN dotnet restore

# Копируем остальной код и собираем в Release
COPY . ./
RUN dotnet publish FocusBoard.Server.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ── Стадия 2: runtime ────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

USER app

COPY --from=build /app/publish ./

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "FocusBoard.Server.dll"]