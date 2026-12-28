# 안드로이드 앱의 서명 키를 만들고 GitHub 비밀 값에 넣는다 (Windows). macOS·Linux·Git Bash는 android-key.sh를 쓴다. 하는 일은 같다.
#
#   1. 키가 없으면 홈 폴더의 pray-to-keys에 키(pray-to.keystore)와 무작위 비밀번호(github-secrets.env)를 만든다. 있으면 그대로 쓴다.
#   2. 둘을 GitHub의 비밀 값 ANDROID_KEYSTORE_BASE64와 ANDROID_KEYSTORE_PASSWORD로 올린다(gh가 있고 로그인돼 있어야 한다).
#
# 사용법: powershell -ExecutionPolicy Bypass -File DevTools/Local/android-key.ps1 [-NewKey]
#   -NewKey는 GitHub에 이미 키가 있는데 그 키를 정말 잃었을 때만. 새 키로 서명한 앱은 전에 깐 앱 위에 깔리지 않는다.
#
# 이 폴더는 저장소 밖이다. 통째로 USB나 비밀번호 관리자에 백업하고, 남에게 주거나 저장소·채팅에 올리지 않는다.
# 자세한 것은 Docs/Updates.md의 "서명 키".
param([switch]$NewKey)

try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }
$repository = 'LeArc6910/pray-to'
$folder = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'pray-to-keys'
$key = Join-Path $folder 'pray-to.keystore'
$secrets = Join-Path $folder 'github-secrets.env'
$keyAlias = 'pray-to'

function Stop-With([string[]]$lines) {
    foreach ($line in $lines) { Write-Host $line -ForegroundColor Red }
    exit 1
}

function Find-Keytool {
    $candidates = @()
    if ($env:JAVA_HOME) { $candidates += (Join-Path $env:JAVA_HOME 'bin/keytool.exe'), (Join-Path $env:JAVA_HOME 'bin/keytool') }
    $onPath = Get-Command keytool -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($onPath) { $candidates += $onPath.Source }
    if ($env:ProgramFiles) {
        $candidates += Get-ChildItem (Join-Path $env:ProgramFiles 'Unity/Hub/Editor/*/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool.exe') -ErrorAction SilentlyContinue |
            ForEach-Object { $_.FullName }
    }
    foreach ($candidate in $candidates) { if (Test-Path $candidate) { return $candidate } }
    return $null
}

$canUpload = $false
$uploaded = @()
if (Get-Command gh -ErrorAction SilentlyContinue) {
    $uploaded = @(& gh secret list --repo $repository)
    $canUpload = $LASTEXITCODE -eq 0
}

$keytool = Find-Keytool
if (-not $keytool) {
    Stop-With 'keytool이 없습니다. Unity Hub > 설치 > 6000.6.3f1 > 모듈 추가에서 "Android Build Support"의 OpenJDK를 깔거나 JDK 17을 까세요(winget install Microsoft.OpenJDK.17).'
}
$hasKey = Test-Path $key
$hasSecrets = Test-Path $secrets
if ($hasKey -and $hasSecrets) {
    Write-Host "이미 있는 키를 씁니다: $folder"
} elseif ($hasKey -or $hasSecrets) {
    Stop-With "$folder 에 키와 비밀번호 가운데 하나만 있습니다. 백업에서 둘 다 되돌려 놓고 다시 하세요."
} else {
    if ($canUpload -and -not $NewKey -and ($uploaded -match '^ANDROID_KEYSTORE_BASE64')) {
        Stop-With 'GitHub에는 이미 키가 있는데 이 컴퓨터에는 없습니다. 새로 만들면 지금까지 깐 앱을 업데이트할 수 없게 됩니다.',
            "백업한 pray-to-keys 폴더를 $folder 에 되돌려 놓고 다시 하세요. 정말 잃었으면 -NewKey를 붙입니다."
    }
    New-Item -ItemType Directory -Force $folder | Out-Null
    $bytes = New-Object byte[] 24
    $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $random.GetBytes($bytes)
    $random.Dispose()
    $env:PRAY_TO_KEY_PASSWORD = -join ($bytes | ForEach-Object { $_.ToString('x2') })
    & $keytool -genkeypair -keystore $key -storetype PKCS12 -storepass:env PRAY_TO_KEY_PASSWORD -alias $keyAlias -keyalg RSA -keysize 4096 -validity 18250 -dname 'CN=pray-to'
    if ($LASTEXITCODE -ne 0) { Stop-With '키를 만들지 못했습니다. 위 메시지를 보세요.' }
    $text = "ANDROID_KEYSTORE_BASE64=$([Convert]::ToBase64String([IO.File]::ReadAllBytes($key)))`nANDROID_KEYSTORE_PASSWORD=$($env:PRAY_TO_KEY_PASSWORD)`n"
    # Without a byte order mark, which gh would take for part of the first name.
    [IO.File]::WriteAllText($secrets, $text, (New-Object System.Text.UTF8Encoding $false))
    Write-Host "키를 만들었습니다: $folder"
}

$passwordLine = [IO.File]::ReadAllLines($secrets) | Where-Object { $_.StartsWith('ANDROID_KEYSTORE_PASSWORD=') } | Select-Object -First 1
$env:PRAY_TO_KEY_PASSWORD = "$passwordLine" -replace '^ANDROID_KEYSTORE_PASSWORD=', ''
$listed = @(& $keytool '-J-Duser.language=en' -list -v -keystore $key -storepass:env PRAY_TO_KEY_PASSWORD -alias $keyAlias)
$opened = $LASTEXITCODE -eq 0
Remove-Item Env:PRAY_TO_KEY_PASSWORD -ErrorAction SilentlyContinue
if (-not $opened) { Stop-With '키가 github-secrets.env의 비밀번호로 열리지 않습니다. 백업에서 폴더를 되돌려 놓고 다시 하세요.' }
$print = ("$($listed -match 'SHA256: ' | Select-Object -First 1)" -replace '^.*SHA256: ', '' -replace ':', '').Trim().ToLowerInvariant()
Write-Host "키 지문(SHA-256, 비밀이 아니다. 빌드 결과에 나오는 것과 같아야 한다): $print"

if (-not $canUpload) {
    Write-Host ''
    Stop-With 'GitHub에는 아직 올리지 못했습니다. 둘 가운데 하나를 하세요.',
        '  - gh를 깔고(winget install GitHub.cli) gh auth login 뒤 이 명령을 다시 친다',
        "  - https://github.com/$repository/settings/secrets/actions 에서 New repository secret으로 $secrets 의 두 줄을 넣는다(= 앞이 이름, 뒤가 값)"
}
& gh secret set --repo $repository --env-file $secrets
if ($LASTEXITCODE -ne 0) { Stop-With 'GitHub 비밀 값에 올리지 못했습니다. 위 메시지를 보고 같은 명령을 다시 치세요. 만든 키는 그대로 씁니다.' }
Write-Host ''
Write-Host "GitHub 비밀 값에 올렸습니다. 이제 $folder 폴더를 통째로 다른 곳(USB, 비밀번호 관리자)에 백업하세요." -ForegroundColor Green
Write-Host '이 키를 잃으면 이미 깐 앱을 업데이트할 수 없습니다. 저장소, 채팅, 공개된 곳에는 올리지 마세요.'
exit 0
