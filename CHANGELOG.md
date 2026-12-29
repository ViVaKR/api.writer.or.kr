# Changelog

버전은 `v108.MINOR.PATCH` 형식을 씁니다. 108은 고정입니다.

## [Unreleased]

- 바둑 AI 대국 `POST /baduk/move` (사람 흉내 급수, IP별 분당 60회)
### Added
- 바둑 형세 판단 중계 `POST /baduk/analyze` (익명 허용, IP별 분당 12회)

### Fixed
- CORS, 처리율 제한, Forwarded Headers, 오류 처리를 파이프라인에 연결

### 예정
- CORS, DB 마이그레이션, Identity·JWT, 이메일
- M1 바둑 중계(KataGo) 연동

## [v108.0.1] - 2026-12-28
첫 쿠버네티스 배포. 뼈대를 세우고 길을 뚫었습니다.

### Added
- ARM64 멀티 스테이지 Dockerfile (비 root 실행)
- `k8s/writer-api.yaml` (Deployment, Service, PVC)
- 배포 스크립트 `publish.ps1`
- `/healthz` 상태 확인
- Redis 기반 DataProtection

### Fixed
- Dockerfile에 `Writer.Migrations.csproj` 복사가 빠져 publish가 실패하던 문제
