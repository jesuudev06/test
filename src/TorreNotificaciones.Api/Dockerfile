FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/TorreNotificaciones.Core/TorreNotificaciones.Core.csproj src/TorreNotificaciones.Core/
COPY src/TorreNotificaciones.Mensajeria/TorreNotificaciones.Mensajeria.csproj src/TorreNotificaciones.Mensajeria/
COPY src/TorreNotificaciones.Api/TorreNotificaciones.Api.csproj src/TorreNotificaciones.Api/
RUN dotnet restore src/TorreNotificaciones.Api/TorreNotificaciones.Api.csproj

COPY src/TorreNotificaciones.Core/ src/TorreNotificaciones.Core/
COPY src/TorreNotificaciones.Mensajeria/ src/TorreNotificaciones.Mensajeria/
COPY src/TorreNotificaciones.Api/ src/TorreNotificaciones.Api/

RUN dotnet publish src/TorreNotificaciones.Api/TorreNotificaciones.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TorreNotificaciones.Api.dll"]
