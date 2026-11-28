# Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
# Build context: the repository root (Railway: set the Dockerfile path to dotnet/AnointedAutomation.Voice.Host/Dockerfile).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY dotnet ./dotnet
RUN dotnet publish dotnet/AnointedAutomation.Voice.Host/AnointedAutomation.Voice.Host.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER app
ENTRYPOINT ["dotnet", "AnointedAutomation.Voice.Host.dll"]
