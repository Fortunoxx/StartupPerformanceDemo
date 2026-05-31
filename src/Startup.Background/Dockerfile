FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY StartupPerformanceDemo.slnx ./
COPY src/Startup.Background/Startup.Background.csproj src/Startup.Background/
COPY src/Startup.Common/Startup.Common.csproj src/Startup.Common/
RUN dotnet restore src/Startup.Background/Startup.Background.csproj

COPY . .
RUN dotnet publish src/Startup.Background/Startup.Background.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Startup.Background.dll"]
