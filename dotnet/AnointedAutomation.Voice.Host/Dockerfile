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
