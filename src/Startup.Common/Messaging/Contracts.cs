namespace Startup.Common.Messaging;

public static class QueueNames
{
    public const string UsersBus = "startup-users-bus";
}

public sealed record GetUsersQuery(int Take = 100);

public sealed record GetUsersViaBus(int Take = 100);

public sealed record UsersResult(int RequestedTake, string TableName, string JsonPayload, long DurationMs);
