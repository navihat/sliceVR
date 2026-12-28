# PowerShell 7. Use the committed project plus current XR scripts in a disposable workspace.
param(
    [string]$Editor = 'C:/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor',
    [string]$Staging,
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$revision = git -C $root rev-parse HEAD
if ($LASTEXITCODE) { throw 'Không đọc được commit hiện tại.' }
if (!$Staging) {
    $Staging = Join-Path $env:TEMP ('SliceVR-P0-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $Staging | Out-Null
    git -C $root archive --format=tar --output="$Staging/source.tar" HEAD Assets Packages ProjectSettings
    if ($LASTEXITCODE) { throw 'Lỗi xuất dự án.' }
    tar -xf "$Staging/source.tar" -C $Staging
    if ($LASTEXITCODE) { throw 'Lỗi giải nén dự án.' }
    Set-Content "$Staging/p0-revision.txt" $revision
}
$Staging = (Resolve-Path -LiteralPath $Staging).Path
if ((Split-Path $Staging -Parent) -ne (Resolve-Path $env:TEMP).Path -or
    (Split-Path $Staging -Leaf) -notlike 'SliceVR-P0-*' -or
    (Get-Content "$Staging/p0-revision.txt") -ne $revision -or
    (Get-Item "$Staging/Assets/Plugins/NCalc.dll").Length -lt 500) {
    throw 'Cần bản sao P0 đúng commit và đủ dữ liệu Git LFS.'
}
Write-Output "Staging $Staging"
$android = "$Editor/Data/PlaybackEngines/AndroidPlayer"
$jdk = "$android/OpenJDK/bin"
$plugins = "$Staging/Assets/Plugins/Android"
$classes = "$Staging/DeviceBuild/classes"
New-Item -ItemType Directory -Force -Path $plugins,$classes | Out-Null
$files = Get-ChildItem "$root/Assets/_Project/XR" -Recurse -Filter '*.cs' -File
foreach ($file in $files) {
    $rel = [IO.Path]::GetRelativePath($root, $file.FullName)
    Copy-Item -LiteralPath $file.FullName -Destination "$Staging/$rel" -Force
}
Copy-Item "$PSScriptRoot/MainDeviceBuild.cs" "$Staging/Assets/Scenes/Editor" -Force
& "$jdk/javac.exe" -encoding UTF-8 -classpath "$android/SDK/platforms/android-36/android.jar" -d $classes "$PSScriptRoot/PixelProbe.java"
if ($LASTEXITCODE) { throw 'Lỗi biên dịch bộ đo Android.' }
& "$jdk/jar.exe" cf "$plugins/PixelProbe.jar" -C $classes vn/slicevr/measure
if ($LASTEXITCODE) { throw 'Lỗi tạo thư viện bộ đo.' }
$launcher = Get-Content "$android/Tools/GradleTemplates/launcherTemplate.gradle" -Raw
$launcher.Replace('**APPLICATIONID**','vn.slicevr.main.xrtest').Replace('**VERSIONNAME**','0.9.5-main-p0').Replace('**VERSIONCODE**','14') |
    Set-Content "$plugins/launcherTemplate.gradle" -Encoding utf8NoBOM

function Invoke-MainUnity([string]$Tag, [string]$Options) {
    $log = "$Staging/$Tag.log"
    $process = Start-Process -WindowStyle Hidden -FilePath "$Editor/Unity.exe" -ArgumentList "-batchmode -nographics -projectPath `"$Staging`" -buildTarget Android $Options -logFile `"$log`"" -PassThru
    $process.WaitForExit()
    Select-String -LiteralPath $log -Pattern '\[MAIN-APK\]|error CS|BuildFailedException|Error building Player' | ForEach-Object { $_.Line }
    if ($process.ExitCode) { throw "Unity lỗi. Xem $log" }
}
if ($Test) {
    Invoke-MainUnity 'p0tests' "-runTests -testPlatform EditMode -testResults `"$Staging/p0tests.xml`""
    [xml]$result = Get-Content "$Staging/p0tests.xml" -Raw
    if ($result.'test-run'.result -ne 'Passed') { throw 'EditMode chưa đạt.' }
    Write-Output "EditMode $($result.'test-run'.passed)/$($result.'test-run'.total)"
}
Invoke-MainUnity 'p0build' '-quit -executeMethod SliceVR.XR.Editor.MainDeviceBuild.Run'
$name = 'SliceVR-Main-v0.9.5-P0'
$apk = "$Staging/DeviceBuild/$name.apk"
$info = & "$android/SDK/build-tools/36.0.0/aapt.exe" dump badging $apk
if ($LASTEXITCODE -or $info[0] -notmatch "name='vn\.slicevr\.main\.xrtest' versionCode='14'" -or
    !($info -match "native-code: 'arm64-v8a'") -or $info -match 'android.permission.CAMERA') {
    throw 'Kiểm tra lại mã gói, kiến trúc và quyền của APK.'
}
$dest = "$root/Builds/Android"
New-Item -ItemType Directory -Path $dest -Force | Out-Null
Copy-Item -LiteralPath $apk -Destination $dest -Force
@("base=$revision", "scene=Assets/Scenes/Main.unity", "sha256=$((Get-FileHash $apk).Hash)",
    ($info | Where-Object { $_ -match '^(package|sdkVersion|targetSdkVersion|uses-permission|native-code):' }),
    (Get-FileHash -LiteralPath ($files.FullName + @("$PSScriptRoot/PixelProbe.java","$PSScriptRoot/MainDeviceBuild.cs","$PSCommandPath")) |
        ForEach-Object { "$($_.Hash) $([IO.Path]::GetRelativePath($root, $_.Path))" })) |
    Set-Content "$dest/$name.build.txt"
Write-Output "$dest/$name.apk"
