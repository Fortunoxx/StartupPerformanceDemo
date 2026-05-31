using System.Diagnostics;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Startup.Background.Consumers;
using Startup.Background.Warmup;
using Startup.Common.Data;
using Startup.Common.Messaging;
using Startup.Common.Services;
using Startup.Common.Warmup;

var startupTimer = Stopwatch.StartNew();
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<StartupDbContext>(options =>
	options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer")));

builder.Services.AddScoped<IUserReadService, UserReadService>();
builder.Services.AddScoped<IWarmupTask, EfCoreModelWarmupTask>();
builder.Services.AddScoped<IWarmupTask, UsersBusRoundTripWarmupTask>();
builder.Services.AddScoped<IWarmupService, StartupWarmupService>();

builder.Services.AddMassTransit(configurator =>
{
	configurator.SetKebabCaseEndpointNameFormatter();
	configurator.AddConsumer<GetUsersViaBusConsumer>();
	configurator.AddRequestClient<GetUsersViaBus>(new Uri($"queue:{QueueNames.UsersBus}"));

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

		bus.ReceiveEndpoint(QueueNames.UsersBus, endpoint =>
		{
			endpoint.PrefetchCount = 32;
			endpoint.ConcurrentMessageLimit = 8;
			endpoint.ConfigureConsumer<GetUsersViaBusConsumer>(context);
		});
	});
});

builder.Services.Configure<MassTransitHostOptions>(options =>
{
	options.WaitUntilStarted = true;
	options.StartTimeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddOpenTelemetry()
	.ConfigureResource(resource => resource.AddService("startup-background"))
	.WithTracing(tracing =>
	{
		tracing
			.AddHttpClientInstrumentation()
			.AddSource("MassTransit")
			.AddOtlpExporter(options =>
			{
				options.Endpoint = new Uri(builder.Configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://localhost:4317");
			});
	});

var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup.Background");

await host.StartAsync();

using (var scope = host.Services.CreateScope())
{
	var warmup = scope.ServiceProvider.GetRequiredService<IWarmupService>();
	var warmupReport = await warmup.WarmAsync(CancellationToken.None);
	logger.LogInformation("{Report}", warmupReport.ToMultilineReport("Startup.Background"));
}

logger.LogInformation("Startup.Background is ready. StartupDurationMs={DurationMs}", startupTimer.ElapsedMilliseconds);

await host.WaitForShutdownAsync();
