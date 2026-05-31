# Project
## issue
the issue we found in production is a slow startup speed for the first request that goes to an web api endpoint.
## analysis
we use ef core with quite a number of entities using sql server as database.
we also use masstransit with its mediator implementation and bus, using rabbitmq as transport.
in the logs we see a lot of time consumed during ef-core initialization, as well as creating and binding to queues.
## purpose
in this project, i want to reproduce this behavior. to do so, i would need a c# web application with at least 2 endpoints.
the first endpoint should trigger a mediator consumer that performs a query against the database. let's say query all users.
the second endpoint should trigger a bus consumer (using a rabbitmq queue) that performs another query against the database.
## steps
- spin up a sql server 2022 container
  - use database backup R:\StartupPerformanceDemo\src\Startup.Assets\TechStackDatabase.bak to import backup
- spin up rabbitmq container masstransit/rabbitmq:latest
- spin up jaeger container jaegertracing/jaeger-latest
- build a c# web api
  - one endpoint "GET /users" with masstransit mediator consumer (controller and consumer within startup.web)
  - one endpoint "GET /users/bus" with masstransit bus consumer (controller in startup.web, bus consumer in startup.background, startup.background)
  - data access via efcore
  - create docker container for startup.web
  - create docker container for startup.background, which is a background process
  - add swagger
  - add scalar
  - add vs code startup settings
- after the initial infrastructure and apis are working, we will create a IWarumupService that we will inject in the startup process. but for now, we will just prepare it but commented out.