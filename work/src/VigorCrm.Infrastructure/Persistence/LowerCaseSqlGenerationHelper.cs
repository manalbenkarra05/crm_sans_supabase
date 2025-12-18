using Microsoft.EntityFrameworkCore.Storage;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal;

namespace VigorCrm.Infrastructure.Persistence;

public class LowerCaseSqlGenerationHelper : NpgsqlSqlGenerationHelper
{
    public LowerCaseSqlGenerationHelper(RelationalSqlGenerationHelperDependencies dependencies)
        : base(dependencies)
    {
    }

    public override string DelimitIdentifier(string identifier)
    {
        return base.DelimitIdentifier(identifier.ToLowerInvariant());
    }

    public override string DelimitIdentifier(string name, string schema)
    {
        return base.DelimitIdentifier(name.ToLowerInvariant(), schema?.ToLowerInvariant());
    }
}

