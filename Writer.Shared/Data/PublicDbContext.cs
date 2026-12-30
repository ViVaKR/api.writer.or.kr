using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Writer.Core.Entities.Public;
using Writer.Shared.Constants;
using Writer.Shared.Extensions;
using static Writer.Shared.Configurations.SchemaMarkers;

namespace Writer.Shared.Data;

public class PublicDbContext(DbContextOptions<PublicDbContext> options) : DbContext(options)
{
    /// <summary>
    /// 파일데이터
    /// </summary>
    public DbSet<FileData> FileDatas => Set<FileData>();

    public DbSet<BadukProfile> BadukProfiles => Set<BadukProfile>();
    public DbSet<BadukGame> BadukGames => Set<BadukGame>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.RegisterModelCreating(SchemaTypes.Public);

        builder.ApplyConfigurationsFromAssembly(
            Assembly.GetExecutingAssembly(),
            type => type is { IsInterface: false, IsAbstract: false } &&
                    (typeof(IPublicConfiguration).IsAssignableFrom(type) ||
                    typeof(ICommentConfiguration).IsAssignableFrom(type))
        );
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<Pgvector.Vector>().HaveColumnType(PgTypes.Vector);
        builder.Properties<DateTime>().HaveColumnType(PgTypes.TimestampTz);
        builder.Properties<DateTime?>().HaveColumnType(PgTypes.TimestampTz);
    }
}
