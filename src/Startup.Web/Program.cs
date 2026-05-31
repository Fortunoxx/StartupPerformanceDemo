using System.Diagnostics;
using System.Threading;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Startup.Common.Data;
using Startup.Common.Messaging;
using Startup.Common.Services;
using Startup.Common.Warmup;
using Startup.Web.Consumers;

var startupTimer = Stopwatch.StartNew();
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<StartupDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer")));

builder.Services.AddScoped<IUserReadService, UserReadService>();
builder.Services.AddSingleton<IWarmupService, NoopWarmupService>();

builder.Services.AddMediator(configurator =>
{
    configurator.AddConsumer<GetUsersQueryConsumer>();
});

builder.Services.AddMassTransit(configurator =>
{
    configurator.SetKebabCaseEndpointNameFormatter();

    var rabbitMqHost = builder.Configuration["RabbitMq:Host"] ?? "localhost";
    var rabbitMqPort = ushort.TryParse(builder.Configuration["RabbitMq:Port"], out var parsedRabbitMqPort)
        ? parsedRabbitMqPort
        : (ushort)5672;

    configurator.UsingRabbitMq((context, bus) =>
    {
        bus.Host(rabbitMqHost, rabbitMqPort, "/", host =>
        {
            host.Username(builder.Configuration["RabbitMq:Username"] ?? "guest");
            host.Password(builder.Configuration["RabbitMq:Password"] ?? "guest");
        });

        bus.ConfigureEndpoints(context);
    });

    configurator.AddRequestClient<GetUsersViaBus>(new Uri($"queue:{QueueNames.UsersBus}"));
});

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("startup-web"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSource("MassTransit")
            .AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri(builder.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:4317");
            });
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

var firstRequestFlag = 0;

app.Use(async (context, next) =>
{
    var isFirstRequest = Interlocked.CompareExchange(ref firstRequestFlag, 1, 0) == 0;
    var requestTimer = isFirstRequest ? Stopwatch.StartNew() : null;

    await next();

    if (requestTimer is not null)
    {
        requestTimer.Stop();
        app.Logger.LogWarning(
            "First request completed. Path={Path} Status={StatusCode} DurationMs={DurationMs}",
            context.Request.Path,
            context.Response.StatusCode,
            requestTimer.ElapsedMilliseconds);
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapScalarApiReference("/scalar", options =>
    {
        options.Title = "Startup Performance Demo API";
    });
}

app.MapGet("/users", async (int? take, MassTransit.Mediator.IMediator mediator, CancellationToken cancellationToken) =>
{
    var queryTake = take.GetValueOrDefault(100);
    var client = mediator.CreateRequestClient<GetUsersQuery>();
    var response = await client.GetResponse<UsersResult>(new GetUsersQuery(queryTake), cancellationToken);

    return Results.Content(response.Message.JsonPayload, "application/json");
})
.WithName("GetUsersViaMediator")
.Produces(StatusCodes.Status200OK, contentType: "application/json");

app.MapGet("/users/bus", async (int? take, IRequestClient<GetUsersViaBus> requestClient, CancellationToken cancellationToken) =>
{
    var queryTake = take.GetValueOrDefault(100);
    var response = await requestClient.GetResponse<UsersResult>(new GetUsersViaBus(queryTake), cancellationToken);

    return Results.Content(response.Message.JsonPayload, "application/json");
})
.WithName("GetUsersViaBus")
.Produces(StatusCodes.Status200OK, contentType: "application/json");

// var warmup = app.Services.GetRequiredService<IWarmupService>();
// await warmup.WarmAsync(CancellationToken.None);

app.Lifetime.ApplicationStarted.Register(() =>
{
    app.Logger.LogInformation("Startup.Web is ready. StartupDurationMs={DurationMs}", startupTimer.ElapsedMilliseconds);
});

app.Run();
