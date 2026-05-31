using System.Diagnostics;
using MassTransit;
using Startup.Common.Messaging;
using Startup.Common.Services;

namespace Startup.Web.Consumers;

public sealed class GetUsersQueryConsumer(IUserReadService userReadService) : IConsumer<GetUsersQuery>
{
    public async Task Consume(ConsumeContext<GetUsersQuery> context)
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
