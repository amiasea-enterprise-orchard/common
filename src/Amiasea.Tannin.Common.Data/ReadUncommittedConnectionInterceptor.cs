using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Amiasea.Tannin.Common.Data;

public sealed class ReadUncommittedConnectionInterceptor
    : DbConnectionInterceptor
{
    public override void ConnectionOpened(
        DbConnection connection,
        ConnectionEndEventData eventData)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            "SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED";

        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED";

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}