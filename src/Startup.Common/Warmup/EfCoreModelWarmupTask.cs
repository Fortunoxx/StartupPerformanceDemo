using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Startup.Common.Data;

namespace Startup.Common.Warmup;

public sealed class EfCoreModelWarmupTask : IWarmupTask
{
    private readonly IServiceScopeFactory _scopeFactory;

    public EfCoreModelWarmupTask(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public string Name => "efcore-model";

    public async Task<string?> WarmAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<StartupDbContext>();

        _ = dbContext.Model;
        await dbContext.Database.ExecuteSqlRawAsync("SELECT 'efcore-warmup'", cancellationToken);

        return "Model initialized and SQL connectivity verified";
    }
}
