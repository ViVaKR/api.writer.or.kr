using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Writer.Shared.Constants;
using Writer.Shared.Extensions;

namespace Writer.Shared.Data;

public class PublicDbContextFactory : IDesignTimeDbContextFactory<PublicDbContext>
{
    public PublicDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PublicDbContext>()
               .UseDbMigration(SchemaTypes.Public).Options;

        return new PublicDbContext(options);
    }
}
