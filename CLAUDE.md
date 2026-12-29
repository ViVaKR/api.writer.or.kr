# CLAUDE.md — 작업 인수인계

## 다음 작업: 바둑 KataGo 중계
- 흐름: Angular -> POST /baduk/analyze (이 API) -> M1 baduk-bridge -> KataGo
- 설정: Baduk:BaseUrl, Baduk:ApiKey, Baduk:TimeoutSeconds
- 중계 API: GET /health, POST /analyze, 헤더 X-Api-Key
- 요청: { "moves": [["B","Q16"],["W","D4"]], "komi": 6.5 }
- 응답: scoreLead, winrate(흑 기준), best, ownership(361개, A19부터 행 순서)
- 오류: 400 잘못된 수, 401 키, 429 혼잡, 504 시간 초과
- 로그인: 프론트에 로그인 화면이 생기기 전까지 익명 허용 + IP별 분당 12회
- 상태 (2026-12-29): 중계 코드 작성, 빌드·배포 확인 전. 다음은 프론트의 `/kata` 를 이 API 로 교체
- 프론트 저장소: https://github.com/ViVaKR/writer.or.kr (지금은 개발용 /kata 프록시)

## 함께 일하는 방식
- 한국어로 답한다. 호칭은 "법우님", 유쾌하되 정확하게.
- 확인한 것과 짐작한 것을 구분해서 말한다.
- 비밀 값은 코드, 문서, 대화, 캡처에 남기지 않는다.

## 프로젝트
writer.or.kr(Angular)용 .NET 11 API. 구성과 배포 절차는 `README.md`, 이력은 `CHANGELOG.md`.
Buddham 솔루션을 참조해 복사해 온 초기 상태이며, 기능은 하나씩 옮긴다.

## 지켜야 할 규칙
- 계층: `Core → Shared → (Api, Migrations)`. `Api`는 `Migrations`도 참조하므로
  Dockerfile에 그 `csproj`의 `COPY` 줄이 있어야 한다.
- DBMS는 `vivabm-data`의 PostgreSQL 하나. Redis만 네임스페이스별로 둔다.
- 앱은 `writer`, 마이그레이션은 `writer_master`. `_master`를 클러스터의 앱에 넘기지 않는다.
- Secret: `writer-db-secret`(WRITER_PASSWORD),
  `writer-app-secret`(JwtConfig__Key, Baduk__ApiKey, EmailConfig__Password).
- Secret 값을 바꿔도 DB 비밀번호는 바뀌지 않는다. 둘을 함께 바꾸고 파드를 재시작한다.
- 컨테이너는 UID 1654, 포트 8080, 상태 확인은 `/healthz`, NodePort 31400.
- KataGo는 M1에 둔다(GPU). API는 호출만 하며 키를 브라우저에 주지 않는다.

## 자주 났던 실수
- 복사 후 남는 흔적: `git grep -n -i -E 'buddham|co\.kr' --untracked`
- 도메인은 `writer.or.kr` (`co.kr` 아님).
- 설정 구역 이름은 `JwtConfig`, `EmailConfig`.

## 현재 상태 (2026-12-28)
완료: 첫 배포(v108.0.1, 1/1 Running), 노드에서 `/healthz` 200,
writer DB의 확장(vector, postgis)과 기본 권한 확인.

`Program.cs`는 뼈대: DataProtection(Redis), Controllers, HealthChecks.

## 다음 할 일
1. nginx 적용 후 `https://api.writer.or.kr/healthz` 확인
2. CORS 추가 (`https://writer.or.kr`)
3. DB 연결과 첫 마이그레이션
4. Identity, JWT, 이메일 (`IOptions` 바인딩)
5. `BadukController` 연동, 인증 전에는 nginx 요청 제한
6. baduk-bridge를 M1에서 `launchd`로 상시 실행

## 확인이 필요한 것
- `writer-grants.sql`(DB·public 스키마 권한)을 실행했는지
- nginx 설정을 서버에 반영했는지
- `[Authorize]` 없이 `/Baduk/`를 공개하지 않았는지
