# Startup Performance Demo

## Problem
The production issue is slow startup on the first incoming API request.

## Why this happens
The target reproduction combines two startup-heavy components:
- EF Core initialization against SQL Server
- MassTransit startup with RabbitMQ topology/queue binding

## Goal
Reproduce cold-start behavior with two endpoint paths:
- GET /users -> MassTransit mediator consumer in Startup.Web -> EF Core query
- GET /users/bus -> MassTransit bus request -> RabbitMQ queue -> consumer in Startup.Background -> EF Core query

## Current implemented setup
- Solution: StartupPerformanceDemo.slnx
- Projects:
  - Startup.Web (minimal API host)
  - Startup.Background (worker host for bus consumer)
  - Startup.Common (contracts + EF Core shared data access)
- Infrastructure:
  - SQL Server 2022
  - RabbitMQ (masstransit/rabbitmq)
  - Jaeger all-in-one
- API docs:
  - Swagger UI
  - Scalar reference UI
- Warmup placeholder:
  - IWarmupService registered with no-op implementation and commented startup invocation

## Prerequisites
- .NET SDK 10
- Docker Desktop with docker compose
- Ports available: 5108, 14333, 5673, 15673, 16686, 14317, 14318

## Local run (containerized)
1. Build and start all containers.

```bash
docker compose up -d --build
```

2. Restore backup into SQL Server.

```bash
docker cp ./src/Startup.Assets/TechStackDatabase.bak startup-sql:/tmp/TechStackDatabase.bak
docker cp ./src/Startup.Assets/restore-techstack.sql startup-sql:/tmp/restore-techstack.sql
docker exec startup-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Your_strong_Password123" -C -i /tmp/restore-techstack.sql
```

3. Verify API is running.

```bash
curl http://localhost:5108/users
curl http://localhost:5108/users/bus
```

4. Open docs and traces.
- Swagger: http://localhost:5108/swagger
- Scalar: http://localhost:5108/scalar
- Jaeger: http://localhost:16686

## Local run (VS Code)
Use the included tasks and launch profiles.

- Tasks:
  - compose-up
  - restore-techstack-db
  - build-all
  - benchmark-coldstart
  - benchmark-coldstart-noreset
- Launch compound:
  - Startup API + Background

## Measure cold-start behavior
1. Recreate cold start:

```bash
docker compose down --volumes
docker compose up -d --build
docker cp ./src/Startup.Assets/TechStackDatabase.bak startup-sql:/tmp/TechStackDatabase.bak
docker cp ./src/Startup.Assets/restore-techstack.sql startup-sql:/tmp/restore-techstack.sql
docker exec startup-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Your_strong_Password123" -C -i /tmp/restore-techstack.sql
```

2. Send first request and capture timing:

```bash
curl -w "\nTotal: %{time_total}s\n" http://localhost:5108/users -o /dev/null -s
curl -w "\nTotal: %{time_total}s\n" http://localhost:5108/users/bus -o /dev/null -s
```

3. Send warm requests and compare:

```bash
curl -w "\nTotal: %{time_total}s\n" http://localhost:5108/users -o /dev/null -s
curl -w "\nTotal: %{time_total}s\n" http://localhost:5108/users/bus -o /dev/null -s
```

4. Optional automated benchmark script:

```powershell
pwsh -NoLogo -NoProfile -File ./scripts/measure-coldstart.ps1 -ResetEnvironment -Take 100 -OutputPath ./artifacts/coldstart-report.md
```

The script writes a markdown summary report to ./artifacts/coldstart-report.md.

5. Quick repeat benchmark without reset:

```powershell
pwsh -NoLogo -NoProfile -File ./scripts/measure-coldstart.ps1 -Take 100 -OutputPath ./artifacts/coldstart-report-noreset.md
```

## Notes
- Startup.Web logs first-request duration and startup duration.
- Startup.Background logs startup duration.
- The user query uses EF Core and SQL Server FOR JSON to avoid hard-coding schema details from backup tables.

## Shutdown

```bash
docker compose down --volumes
```