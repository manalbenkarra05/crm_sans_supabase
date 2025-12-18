using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("DefaultConnection") ?? config.GetConnectionString("PostgreSQL");
        services.AddDbContext<CrmDbContext>(opt =>
            opt.UseNpgsql(cs, o => 
            {
                o.MigrationsHistoryTable("__efmigrationshistory");
                o.SetPostgresVersion(15, 0);
                o.MaxBatchSize(1);
            })
            .ReplaceService<ISqlGenerationHelper, LowerCaseSqlGenerationHelper>());

        return services;
    }
}
