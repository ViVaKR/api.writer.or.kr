using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Writer.Shared.Constants;
using Writer.Shared.Extensions;

namespace Writer.Shared.Data;

public class AuthDbContextFactory : IDesignTimeDbContextFactory<AuthDbContext>
{
    public AuthDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseVivabmMigration(SchemaTypes.Auth).Options;

        return new AuthDbContext(options);
    }
}
