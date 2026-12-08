using Npgsql;

namespace Data.Interfaces;

public interface IDbConnectionFactory
{
    NpgsqlConnection CreateConnection();
}
