# Migrations

## 마이그레이션

```bash

# === [Auth] ===
dotnet ef migrations add InitAuth -p Writer.Migrations  -s Writer.Api -c Writer.Shared.Data.AuthDbContext -o Data/Auth
dotnet ef database update -p Writer.Migrations -s Writer.Api -c Writer.Shared.Data.AuthDbContext

# === [public] ===
dotnet ef migrations add CreateFileData -p Writer.Migrations -s Writer.Api -c Writer.Shared.Data.PublicDbContext -o Data/Public

dotnet ef database update -p Writer.Migrations -s Writer.Api -c PublicDbContext

# === [log] ===
dotnet ef migrations add InitLog -c Writer.Shared.Data.LogDbContext -p Writer.Migrations -s Writer.Api -o Data/Log

dotnet ef database update -p Writer.Migrations -s Writer.Api -c Writer.Shared.Data.LogDbContext

# === [archive] ===
dotnet ef migrations add InitArchive -p Writer.Migrations -s Writer.Api -c Writer.Shared.Data.ArchiveDbContext  -o Data/Archive

dotnet ef database update -p Writer.Migrations -s Writer.Api -c Writer.Shared.Data.ArchiveDbContext
```
