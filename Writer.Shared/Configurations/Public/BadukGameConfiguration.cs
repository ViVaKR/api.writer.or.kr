using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Writer.Core.Entities.Public;
using Writer.Core.EnumTypes;
using Writer.Shared.Constants;
using static Writer.Shared.Configurations.SchemaMarkers;

namespace Writer.Shared.Configurations.Public;

public class BadukGameConfiguration : IEntityTypeConfiguration<BadukGame>, IPublicConfiguration
{
    public void Configure(EntityTypeBuilder<BadukGame> builder)
    {
        builder.ToTable(TableNames.BadukGames, SchemaTypes.Public, t =>
        {
            t.HasCheckConstraint("ck_baduk_games_my_color", "my_color IN ('B', 'W')");
            t.HasCheckConstraint("ck_baduk_games_status", "status IN ('playing', 'finished')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnType(PgTypes.BigInt).ValueGeneratedOnAdd();
        builder.Property(x => x.UserId).HasColumnType(PgTypes.Uuid);
        builder.Property(x => x.MyColor).HasColumnType(PgTypes.Text);
        builder.Property(x => x.OpponentLevel).HasColumnType(PgTypes.Text);
        builder.Property(x => x.Komi).HasPrecision(4, 1);
        builder.Property(x => x.Sgf).HasColumnType(PgTypes.Text);
        builder.Property(x => x.Status).HasColumnType(PgTypes.Text).HasConversion(
            v => v == BadukGameStatus.Finished ? "finished" : "playing",
            v => v == "finished" ? BadukGameStatus.Finished : BadukGameStatus.Playing);
        builder.Property(x => x.Result).HasColumnType(PgTypes.Text);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("NOW()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("NOW()");

        builder.HasIndex(x => new { x.UserId, x.CreatedAt }).HasDatabaseName("ix_baduk_games_user_id_created_at");
    }
}
