# ============================================================
# Writer.Api (ARM64 / Talos 배포용)
# 빌드 컨텍스트는 솔루션 루트:
#   docker buildx build --platform linux/arm64 -f Writer.Api/Dockerfile .
# ============================================================

# ---------- 1단계: restore + publish ----------
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG TARGETARCH
WORKDIR /src

# 공통 속성 / 중앙 패키지 관리 파일을 먼저 복사
COPY ["Directory.Build.props", "Directory.Packages.props", "./"]

# csproj 만 먼저 복사해 restore 레이어를 캐시
COPY ["Writer.Api/Writer.Api.csproj", "Writer.Api/"]
COPY ["Writer.Shared/Writer.Shared.csproj", "Writer.Shared/"]
COPY ["Writer.Core/Writer.Core.csproj", "Writer.Core/"]
COPY ["Writer.Migrations/Writer.Migrations.csproj", "Writer.Migrations/"]
RUN dotnet restore "Writer.Api/Writer.Api.csproj" -a $TARGETARCH

# 나머지 소스 복사 (.dockerignore 로 bin / obj / artifacts / 비밀 파일 제외)
COPY . .
RUN dotnet publish "Writer.Api/Writer.Api.csproj" -c Release -a $TARGETARCH \
  --no-restore -o /app/publish /p:UseAppHost=false

# ---------- 2단계: 실행 이미지 ----------
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

# 필요한 기능을 옮겨 올 때 아래 블록의 주석을 해제
#   libfontconfig1 : SkiaSharp (아바타 썸네일)
#   fonts-nanum    : 이미지에 한글을 그릴 때
#   ffmpeg         : 코드에서 ffmpeg 를 호출할 때
# RUN apt-get update && \
#   apt-get install -y --no-install-recommends libfontconfig1 && \
#   rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# root 가 아닌 계정(UID 1654)으로 실행
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Writer.Api.dll"]
