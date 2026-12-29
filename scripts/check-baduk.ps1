# 바둑 AI 설정 점검 (읽기만 함, 키 값은 출력하지 않음)
#   사용: ./check-baduk.ps1
$ErrorActionPreference = 'Stop'
$ns = 'writer'
$script:fail = 0

function Report([bool]$ok, [string]$text) {
    if ($ok) { Write-Host "[OK]   $text" -ForegroundColor Green }
    else { Write-Host "[FAIL] $text" -ForegroundColor Red; $script:fail++ }
}
function Get-Sha([string]$s) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($s))).ToLower()
}

$json = kubectl -n $ns get deployment writer-api-deploy -o json
if ($LASTEXITCODE -ne 0) { throw 'Deployment 를 읽지 못했습니다.' }
$env_ = ($json | ConvertFrom-Json).spec.template.spec.containers[0].env

$json = kubectl -n $ns get secret writer-app-secret -o json
if ($LASTEXITCODE -ne 0) { throw 'writer-app-secret 을 읽지 못했습니다.' }
$data = ($json | ConvertFrom-Json).data

# 1. 이름 (대소문자까지 정확히)
$envNames = @($env_.name)
$secretNames = @($data.PSObject.Properties.Name)
foreach ($n in 'Baduk__BaseUrl', 'Baduk__TimeoutSeconds') { Report ($envNames -ccontains $n) "Deployment env: $n" }
Report ($secretNames -ccontains 'Baduk__ApiKey') 'Secret 키: Baduk__ApiKey'

# 2. 비슷하지만 다른 이름 (오타 후보)
$expected = 'Baduk__BaseUrl', 'Baduk__TimeoutSeconds', 'Baduk__ApiKey'
$typos = @($envNames + $secretNames | Where-Object { $_ -match 'bad|duk|adu' -and $expected -cnotcontains $_ })
$label = if ($typos.Count) { "오타 후보: $($typos -join ', ')" } else { '오타 후보 없음' }
Report ($typos.Count -eq 0) $label

# 3. 값
$url = ($env_ | Where-Object name -CEQ 'Baduk__BaseUrl').value
Report ($url -ceq 'http://192.168.0.8:5077') "BaseUrl = '$url'"
$timeout = ($env_ | Where-Object name -CEQ 'Baduk__TimeoutSeconds').value
Report ($timeout -match '^\d+$') "TimeoutSeconds = '$timeout'"

$key = $null
if ($secretNames -ccontains 'Baduk__ApiKey') {
    $key = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($data.Baduk__ApiKey))
    Report ($key.Length -ge 32 -and $key -notmatch '\s|["'']') "키 모양 (길이 $($key.Length), 공백·따옴표·줄바꿈 없음)"
}

if ($key) {
    # 4. 실행 중인 파드가 같은 키를 갖고 있는가 (해시만 비교)
    $out = kubectl -n $ns exec deploy/writer-api-deploy -- sh -c 'printf %s "$Baduk__ApiKey" | sha256sum'
    Report ($LASTEXITCODE -eq 0 -and "$out".StartsWith((Get-Sha $key))) '파드의 키 = Secret 의 키 (다르면 rollout restart)'

    # 5. M1 중계가 이 키를 받아 주는가 (이 컴퓨터에서 호출)
    try {
        $res = Invoke-WebRequest "$url/health" -Headers @{ 'X-Api-Key' = $key.Trim() } -TimeoutSec 5
        Report ($res.StatusCode -eq 200) "M1 중계 /health = $($res.StatusCode)"
    }
    catch { Report $false "M1 중계 호출 실패: $($_.Exception.Message)" }
}

if ($script:fail) { Write-Host "`n$script:fail 건 확인 필요" -ForegroundColor Yellow; exit 1 }
Write-Host "`n모두 정상" -ForegroundColor Cyan
