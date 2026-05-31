FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY StartupPerformanceDemo.slnx ./
COPY src/Startup.Web/Startup.Web.csproj src/Startup.Web/
COPY src/Startup.Common/Startup.Common.csproj src/Startup.Common/
RUN dotnet restore src/Startup.Web/Startup.Web.csproj

COPY . .
RUN dotnet publish src/Startup.Web/Startup.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Startup.Web.dll"]
