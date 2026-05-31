namespace Startup.Common.Services;

public interface IUserReadService
{
    Task<UserQueryResult> QueryUsersAsync(int take, CancellationToken cancellationToken);
}

public sealed record UserQueryResult(int RequestedTake, string TableName, string JsonPayload);
