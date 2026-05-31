using MassTransit;
using Startup.Common.Messaging;
using Startup.Common.Warmup;

namespace Startup.Background.Warmup;

public sealed class UsersBusRoundTripWarmupTask : IWarmupTask
{
    private readonly IRequestClient<GetUsersViaBus> _requestClient;
    private readonly IBusControl busControl;

    public UsersBusRoundTripWarmupTask(IRequestClient<GetUsersViaBus> requestClient, IBusControl busControl)
    {
        _requestClient = requestClient;
        this.busControl = busControl;
    }

    public string Name => "users-bus-roundtrip";

    public async Task<string?> WarmAsync(CancellationToken cancellationToken)
    {
        // var response = await _requestClient.GetResponse<UsersResult>(new GetUsersViaBus(1), cancellationToken);
        // return $"ResponseBytes={response.Message.JsonPayload.Length}";

        await busControl.StartAsync(cancellationToken);
        return null;
    }
}
