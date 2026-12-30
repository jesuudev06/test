FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/TorreNotificaciones.Core/TorreNotificaciones.Core.csproj src/TorreNotificaciones.Core/
COPY src/TorreNotificaciones.Worker/TorreNotificaciones.Worker.csproj src/TorreNotificaciones.Worker/
RUN dotnet restore src/TorreNotificaciones.Worker/TorreNotificaciones.Worker.csproj

COPY src/TorreNotificaciones.Core/ src/TorreNotificaciones.Core/
COPY src/TorreNotificaciones.Worker/ src/TorreNotificaciones.Worker/

RUN dotnet publish src/TorreNotificaciones.Worker/TorreNotificaciones.Worker.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TorreNotificaciones.Worker.dll"]
