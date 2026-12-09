using System.Data.Common;

namespace Data.Interfaces;

public interface IDbConnectionFactory
{
    DbConnection CreateConnection();
}
