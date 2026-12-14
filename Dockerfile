FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/TurnosApi/TurnosApi.csproj src/TurnosApi/
RUN dotnet restore src/TurnosApi/TurnosApi.csproj
COPY src/ src/
RUN dotnet publish src/TurnosApi/TurnosApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TurnosApi.dll"]
