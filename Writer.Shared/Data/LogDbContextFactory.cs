using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Writer.Shared.Constants;
using Writer.Shared.Extensions;

namespace Writer.Shared.Data;

public class LogDbContextFactory : IDesignTimeDbContextFactory<LogDbContext>
{
    public LogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<LogDbContext>()
            .UseVivabmMigration(SchemaTypes.Log).Options;

        return new LogDbContext(options);
    }
}
