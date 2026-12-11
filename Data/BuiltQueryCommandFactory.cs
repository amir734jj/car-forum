using System.Data;
using System.Data.Common;
using SqlQueryBuilderAot.Interfaces.Output;

namespace Data;

public sealed record BuiltQueryArguments(
    [property: DbValue(Ignore = true)] IBuiltQuery Query,
    [property: DbValue(Ignore = true)] CancellationToken CancellationToken);

public abstract class BuiltQueryCommandFactory<T> : CommandFactory<T>
{
    // Generated factories override AddParameters, so bind dynamic names in GetCommand.
    public override DbCommand GetCommand(
        DbConnection connection, string sql, CommandType commandType, T args)
    {
        var arguments = GetArguments(args);
        var command = base.GetCommand(connection, sql, commandType, args);
        try
        {
            foreach (var value in arguments.Query.Parameters)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = value.Name;
                parameter.Value = value.Value ?? DBNull.Value;
                command.Parameters.Add(parameter);
            }

            return command;
        }
        catch
        {
            command.Dispose();
            throw;
        }
    }

    public override CancellationToken GetCancellationToken(T args) =>
        GetArguments(args).CancellationToken;

    private static BuiltQueryArguments GetArguments(T args) =>
        args is BuiltQueryArguments arguments
            ? arguments
            : throw new ArgumentException("Expected built query arguments.", nameof(args));

}
