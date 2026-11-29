# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS build
WORKDIR /src

# Kopiujemy pliki konfiguracji i blokad pakietów (cache warstw + WN-13 --locked-mode)
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/HelpDesk.Web/HelpDesk.Web.csproj src/HelpDesk.Web/packages.lock.json src/HelpDesk.Web/

RUN dotnet restore src/HelpDesk.Web/HelpDesk.Web.csproj --locked-mode

COPY src/HelpDesk.Web/ src/HelpDesk.Web/
RUN dotnet publish src/HelpDesk.Web/HelpDesk.Web.csproj \
    -c Release \
    --no-restore \
    -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0.15 AS runtime
WORKDIR /app

ARG APP_VERSION=0.2.0
ARG APP_COMMIT=local

ENV ASPNETCORE_HTTP_PORTS=8080 \
    APP_VERSION=${APP_VERSION} \
    APP_COMMIT=${APP_COMMIT} \
    DOTNET_EnableDiagnostics=0

COPY --from=build --chown=app:app /app/publish ./

# WN-11: Aplikacja uruchamiana jako użytkownik inny niż root
USER app

EXPOSE 8080

ENTRYPOINT ["dotnet", "HelpDesk.Web.dll"]
