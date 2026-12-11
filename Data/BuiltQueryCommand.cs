using System.Data.Common;

namespace Data;

public sealed class BuiltQueryCommand(
    DbConnection connection,
    string sql,
    BuiltQueryArguments parameters,
    DbTransaction? transaction)
{
    public DbConnection Connection { get; } = connection;

    public string Sql { get; } = sql;

    public BuiltQueryArguments Parameters { get; } = parameters;

    public DbTransaction? Transaction { get; } = transaction;
}
