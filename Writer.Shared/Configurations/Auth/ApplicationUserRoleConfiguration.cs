using Microsoft.EntityFrameworkCore;
using Writer.Core.Entities.Auth;
using static Writer.Shared.Configurations.SchemaMarkers;

namespace Writer.Shared.Configurations.Auth;

public class ApplicationUserRoleConfiguration
    : IEntityTypeConfiguration<ApplicationUserRole>, IAuthConfiguration
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<ApplicationUserRole> builder)
    {
        // ur.User
        builder.HasOne(ur => ur.User).WithMany(u => u.UserRoles).HasForeignKey(ur => ur.UserId)
            .IsRequired().OnDelete(DeleteBehavior.Cascade);

        // ur.Role
        builder.HasOne(ur => ur.Role).WithMany(r => r.UserRoles).HasForeignKey(ur => ur.RoleId)
            .IsRequired().OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(ur => ur.Role.DeletedAt == null && ur.User.DeletedAt == null);

        // 복합 PK 설정을 명시
        // 보통 UserId와 RoleId를 묶어서 PK로 쓰는데, 이 순서가 성능에 영향을 줌
        builder.HasKey(ur => new { ur.UserId, ur.RoleId });

        // 만약 특정 역할(Role)을 가진 사용자 전체를 뽑는 일이
        // 특정 역할 (RoleId)을 기준으로 조회하는 퀴리를 위한 역방향 인덱스
        builder.HasIndex(ur => ur.RoleId);
    }
}
