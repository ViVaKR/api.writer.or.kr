# ============================================================
# Buddham.Api (ARM64 / Talos 배포용)
# 빌드 컨텍스트는 솔루션 루트:
#   docker buildx build -f Buddham.Api/Dockerfile .
# ============================================================

# ---------- 1단계: 빌드 + restore ----------
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

RUN sed -i 's|http://archive.ubuntu.com/ubuntu|http://mirror.cloudflare.com/ubuntu|g' /etc/apt/sources.list
RUN apt-get update && \
  apt-get install -y --no-install-recommends curl libfontconfig1 && \
  rm -rf /var/lib/apt/lists/*

# 공통 속성 / 중앙 패키지 관리 파일은 반드시 csproj 보다 먼저 복사
# (restore 가 TargetFramework 와 PackageVersion 을 이 파일들에서 읽음)
COPY ["Directory.Build.props", "Directory.Packages.props", "./"]

# csproj 만 먼저 복사해서 restore 레이어를 캐시
COPY ["Writer.Api/Writer.Api.csproj", "Writer.Api/"]
COPY ["Writer.Shared/Writer.Shared.csproj", "Writer.Shared/"]
COPY ["Writer.Core/Writer.Core.csproj", "Writer.Core/"]
COPY ["Writer.Migrations/Writer.Migrations.csproj", "Writer.Migrations/"]
RUN dotnet restore "Writer.Api/Writer.Api.csproj"

# 나머지 소스 복사 (.dockerignore 가 bin / obj / artifacts 를 걸러냄)
COPY . .

# ---------- 2단계: 퍼블리시 ----------
# publish 가 빌드를 포함하므로 별도의 dotnet build 단계는 두지 않습니다.
FROM build AS publish
WORKDIR /src/Writer.Api
RUN dotnet publish "./Writer.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ---------- 3단계: 최종 실행 이미지 ----------
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

# SkiaSharp 네이티브 라이브러리 의존성 설치
RUN apt-get update && \
  apt-get install -y --no-install-recommends \
  libfontconfig1 \
  libfreetype6 \
  libpng16-16 \
  libicu-dev \
  libgl1 \
  libglib2.0-0 \
  ffmpeg \
  && rm -rf /var/lib/apt/lists/*

COPY --from=publish /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Writer.Api.dll"]
