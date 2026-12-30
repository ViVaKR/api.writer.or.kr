<#
.SYNOPSIS
    ARM64 시대정신 기반 Writer API 배포 스크립트
#>

param(
     [ValidatePattern('^v108\.\d+\.\d+$')]
    [string]$Version = "v108.1.3"
)

$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $true

$ImageName  = "kimbumjun/writer-api"
$Namespace  = "writer"
$Deployment = "writer-api-deploy"
$YamlPath   = "k8s/writer-api.yaml"
# 어디서 실행해도 상대 경로가 맞게
Set-Location $PSScriptRoot

# 빌드 전에 Secret 확인 (없으면 여기서 멈춤)
kubectl get secret writer-db-secret writer-app-secret -n writer | Out-Null

$Stamp   = Get-Date -Format "yyyyMMdd-HHmmss"
$Sha     = (git rev-parse --short HEAD).Trim()
$Tag     = "$Version-$Stamp-$Sha"   # 예: v108.0.1-20261203-121300-a1b2c3d

# 빌드 전에 yaml 자리표시자부터 확인
$Yaml = Get-Content $YamlPath -Raw
if (-not $Yaml.Contains("${ImageName}:__TAG__")) {
    throw "$YamlPath 에 '${ImageName}:__TAG__' 가 없습니다."
}

Write-Host "▶ [1/3] 오직 ARM64 빌드: $Tag" -ForegroundColor Cyan
docker buildx build `
  --platform linux/arm64 `
  -t "${ImageName}:${Tag}" `
  -t "${ImageName}:latest" `
  -f Writer.Api/Dockerfile `
  --push .
Write-Host "Docker Hub Push 완료!" -ForegroundColor Green

Write-Host "▶ [2/3] 새 태그로 배포..." -ForegroundColor Cyan
$Yaml.Replace("__TAG__", $Tag) | kubectl apply -f -

Write-Host "▶ [3/3] 롤아웃 상태 모니터링..." -ForegroundColor Cyan
kubectl rollout status "deployment/$Deployment" -n $Namespace --timeout=180s

Write-Host "🎉 배포 완벽 종료: $Tag" -ForegroundColor Green

# ./publish.ps1                      # v108.0.1
# ./publish.ps1 -Version v108.1.0    # 마이너 올림
#
# # 배포에 지정된 이미지 태그
# kubectl get deployment writer-api-deploy -n writer -o jsonpath='{.spec.template.spec.containers[0].image}'
#
# # 파드가 실제로 쓰는 이미지 digest
# kubectl get pod -n writer -l app=writer-api -o jsonpath='{.items[0].status.containerStatuses[0].imageID}'
#
# # 문제가 생기면 이전 버전으로 롤백
# kubectl rollout undo deployment/writer-api-deploy -n writer
