using Microsoft.EntityFrameworkCore;
using Writer.Shared.Constants;

namespace Writer.Shared.Extensions;

public static class DesignTimeExtensions
{
    public static DbContextOptionsBuilder<T> UseVivabmMigration<T>(
        this DbContextOptionsBuilder<T> builder, string historySchema)
        where T : DbContext
    {
        var cs = DesignTimeHelper.GetMigrationConnectionString<T>();

        builder.UseNpgsql(cs, npg =>
        {
            npg.MigrationsAssembly(AppInfrastructure.MigrationsAssembly);
            npg.UseNetTopologySuite();
            npg.UseVector();
            npg.MigrationsHistoryTable(AppInfrastructure.MigrationHistoryTable, historySchema);
        }).UseSnakeCaseNamingConvention();

        return builder;
    }
}
