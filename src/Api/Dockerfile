FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /source

COPY nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/Api/HelpdeskAdmin.Api.csproj src/Api/
RUN dotnet restore src/Api/HelpdeskAdmin.Api.csproj

COPY src/Api/ src/Api/
RUN dotnet publish src/Api/HelpdeskAdmin.Api.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "HelpdeskAdmin.Api.dll"]
