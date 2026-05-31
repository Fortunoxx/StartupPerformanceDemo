using System.Diagnostics;
using MassTransit;
using Startup.Common.Messaging;
using Startup.Common.Services;

namespace Startup.Background.Consumers;

public sealed class GetUsersViaBusConsumer(IUserReadService userReadService) : IConsumer<GetUsersViaBus>
{
    public async Task Consume(ConsumeContext<GetUsersViaBus> context)
    {
        var timer = Stopwatch.StartNew();
        var result = await userReadService.QueryUsersAsync(context.Message.Take, context.CancellationToken);
        timer.Stop();

        await context.RespondAsync(new UsersResult(
            result.RequestedTake,
            result.TableName,
            result.JsonPayload,
            timer.ElapsedMilliseconds));
    }
}
