FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/TorreNotificaciones.Core/TorreNotificaciones.Core.csproj src/TorreNotificaciones.Core/
COPY src/TorreNotificaciones.Mensajeria/TorreNotificaciones.Mensajeria.csproj src/TorreNotificaciones.Mensajeria/
COPY src/TorreNotificaciones.Dispatcher/TorreNotificaciones.Dispatcher.csproj src/TorreNotificaciones.Dispatcher/
RUN dotnet restore src/TorreNotificaciones.Dispatcher/TorreNotificaciones.Dispatcher.csproj

COPY src/TorreNotificaciones.Core/ src/TorreNotificaciones.Core/
COPY src/TorreNotificaciones.Mensajeria/ src/TorreNotificaciones.Mensajeria/
COPY src/TorreNotificaciones.Dispatcher/ src/TorreNotificaciones.Dispatcher/

RUN dotnet publish src/TorreNotificaciones.Dispatcher/TorreNotificaciones.Dispatcher.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TorreNotificaciones.Dispatcher.dll"]
