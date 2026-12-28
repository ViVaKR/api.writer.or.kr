# api.writer.or.kr — 일필 · 한붓 API

> 한 번의 붓놀림으로 마음을 잇는 곳. **사유의 기록**을 받치는 백엔드입니다.

[writer.or.kr](https://writer.or.kr)(Angular 클라이언트)을 위한 .NET 11 Web API입니다.
ARM64 Talos 쿠버네티스에서 운영합니다.

## 구조

```
브라우저 (writer.or.kr)
   │ HTTPS
 nginx (api.writer.or.kr)
   │
 writer-api  ──► PostgreSQL (vivabm-data, 공용)
   │         ──► Redis (writer 네임스페이스)
   └──────────► baduk-bridge (M1, KataGo)   ※ 연동 예정
```

| 프로젝트 | 역할 |
|---|---|
| `Writer.Core` | 핵심 모델 |
| `Writer.Shared` | 공통 서비스와 확장 |
| `Writer.Api` | Web API (Core, Shared, Migrations 참조) |
| `Writer.Migrations` | EF Core 마이그레이션 |
| `Writer.Tests` | 테스트 |

## 개발 환경 준비

비밀 값은 저장소에 두지 않습니다. `appsettings.json`의 값은 자리표시자입니다.

| 용도 | DB 계정 | 보관 위치 |
|---|---|---|
| 실행 (API) | `writer` | 운영: `writer-db-secret` / 로컬: user-secrets `DefaultConnection` |
| 마이그레이션 | `writer_master` | user-secrets `MigrationConnection` |

## 배포

```powershell
./k8s/setup-secrets.ps1             # 처음, 또는 비밀 값이 바뀔 때 (macOS 키체인)
./publish.ps1 -Version v108.x.y     # ARM64 빌드 → push → 적용 → 롤아웃 확인
```

- 메이저 번호 **108**은 고정이며, 마이너와 패치만 올립니다.
- `k8s/writer-api.yaml`은 `__TAG__` 자리표시자가 있으므로 직접 `kubectl apply` 하지 않습니다.
- 이미지 태그의 SHA는 마지막 커밋 기준입니다. **커밋한 뒤 배포합니다.**

## 확인과 롤백

```powershell
curl -i https://api.writer.or.kr/healthz
kubectl get pods -n writer
kubectl logs -n writer -l app=writer-api --tail=50
kubectl rollout undo deployment/writer-api-deploy -n writer
```
