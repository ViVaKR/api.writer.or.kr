# CLAUDE.md — 작업 인수인계

## 다음 작업: 바둑 KataGo 중계
- 흐름: Angular -> POST /baduk/analyze (이 API) -> M1 baduk-bridge -> KataGo
- 설정: Baduk:BaseUrl, Baduk:ApiKey, Baduk:TimeoutSeconds
- 중계 API: GET /health, POST /analyze, 헤더 X-Api-Key
- 요청: { "moves": [["B","Q16"],["W","D4"]], "komi": 6.5 }
- 응답: scoreLead, winrate(흑 기준), best, ownership(361개, A19부터 행 순서)
- 오류: 400 잘못된 수, 401 키, 429 혼잡, 504 시간 초과
- 로그인: 프론트에 로그인 화면이 생기기 전까지 익명 허용 + IP별 분당 12회
- 상태 (2026-12-30): 형세 판단 운영 중, M1 중계는 launchd. AI 대국 `POST /baduk/move` 추가(IP별 분당 60회), 빌드·배포 확인 전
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

## 다음 할 일
1. 빌드 확인, 마이그레이션 `IdentityProfile`(Auth)·`AddBaduk`(Public) 생성과 적용
2. 프론트: `/auth/confirm-email`, `/auth/reset-password` 화면 (요청은 `withCredentials`)
3. 인증 2단계: 기기별 refresh_tokens 테이블, 필명 유일 인덱스, 탈퇴 익명화, 문구·복사 흔적 정리
4. 동영상 처리를 쓸 때 Dockerfile 에 `ffmpeg` 추가
