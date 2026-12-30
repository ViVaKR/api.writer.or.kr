using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Writer.Core.Entities.Public;
using Writer.Shared.Constants;
using static Writer.Shared.Configurations.SchemaMarkers;

namespace Writer.Shared.Configurations.Public;

public class BadukProfileConfiguration : IEntityTypeConfiguration<BadukProfile>, IPublicConfiguration
{
    public void Configure(EntityTypeBuilder<BadukProfile> builder)
    {
        builder.ToTable(TableNames.BadukProfiles, SchemaTypes.Public, t =>
        {
            t.HasCheckConstraint("ck_baduk_profiles_declared_rank", "declared_rank ~ '^(([1-9]|1[0-8])k|[1-9]d)$'");
            t.HasCheckConstraint("ck_baduk_profiles_preferred_level", "preferred_level ~ '^(([1-9]|1[0-9]|20)k|[1-9]d)$'");
            t.HasCheckConstraint("ck_baduk_profiles_preferred_color", "preferred_color IN ('B', 'W')");
        });

        // auth 는 다른 DbContext 라 외래 키를 걸지 않는다.
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.UserId).HasColumnType(PgTypes.Uuid).ValueGeneratedNever();
        builder.Property(x => x.DeclaredRank).HasColumnType(PgTypes.Text);
        builder.Property(x => x.PreferredLevel).HasColumnType(PgTypes.Text);
        builder.Property(x => x.PreferredColor).HasColumnType(PgTypes.Text);
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("NOW()");
    }
}
