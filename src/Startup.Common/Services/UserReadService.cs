using Microsoft.EntityFrameworkCore;
using Startup.Common.Data;

namespace Startup.Common.Services;

public sealed class UserReadService(StartupDbContext dbContext) : IUserReadService
{
    private const string DefaultUsersTable = "[dbo].[Users]";

    public async Task<UserQueryResult> QueryUsersAsync(int take, CancellationToken cancellationToken)
    {
        var safeTake = Math.Clamp(take, 1, 1000);

        var sql = $"SELECT (SELECT TOP ({safeTake}) * FROM {DefaultUsersTable} FOR JSON PATH, INCLUDE_NULL_VALUES) AS [PayloadJson]";

        var row = await dbContext.UsersJson
            .FromSqlRaw(sql)
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        return new UserQueryResult(safeTake, DefaultUsersTable, row?.PayloadJson ?? "[]");
    }
}
