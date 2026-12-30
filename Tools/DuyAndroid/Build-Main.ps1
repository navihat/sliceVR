# PowerShell 7. Dựng Main từ scene đã commit và mã C# hiện tại của Core, XR, UI và Sandbox/Duy để chạy cả bộ test.
param(
    [string]$Editor = 'C:/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor',
    [string]$Staging,
    [switch]$Test,
    [switch]$Room
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/BuildSources.ps1"
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$revision = git -C $root rev-parse HEAD
if ($LASTEXITCODE) { throw 'Không đọc được commit hiện tại.' }
if (!$Staging) {
    $Staging = Join-Path $env:TEMP ('SliceVR-P0-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $Staging | Out-Null
    Export-SliceProject $root $Staging
    Set-Content "$Staging/p0-revision.txt" $revision
}
$Staging = (Resolve-Path -LiteralPath $Staging).Path
if ((Split-Path $Staging -Parent) -ne (Resolve-Path $env:TEMP).Path -or
    (Split-Path $Staging -Leaf) -notlike 'SliceVR-P0-*' -or
    (Get-Content "$Staging/p0-revision.txt") -ne $revision -or
    (Get-Item "$Staging/Assets/TextMesh Pro/Fonts/LiberationSans.ttf").Length -lt 500) {
    throw 'Cần bản sao P0 đúng commit và đủ dữ liệu Git LFS.'
}
Write-Output "Staging $Staging"
$android = "$Editor/Data/PlaybackEngines/AndroidPlayer"
$jdk = "$android/OpenJDK/bin"
$plugins = "$Staging/Assets/Plugins/Android"
if (!$Room -and (Test-Path "$plugins/DuyRoom.aar")) { throw 'Dùng bản sao riêng cho Main 3DoF.' }
$classes = "$Staging/DeviceBuild/classes"
New-Item -ItemType Directory -Force -Path $plugins,$classes | Out-Null
$files = @(Copy-SliceSources $root $Staging)
Copy-Item "$PSScriptRoot/MainDeviceBuild.cs" "$Staging/Assets/Scenes/Editor" -Force
& "$jdk/javac.exe" -encoding UTF-8 -classpath "$android/SDK/platforms/android-36/android.jar" -d $classes "$PSScriptRoot/PixelProbe.java"
if ($LASTEXITCODE) { throw 'Lỗi biên dịch bộ đo Android.' }
& "$jdk/jar.exe" cf "$plugins/PixelProbe.jar" -C $classes vn/slicevr/measure
if ($LASTEXITCODE) { throw 'Lỗi tạo thư viện bộ đo.' }
$launcher = Get-Content "$android/Tools/GradleTemplates/launcherTemplate.gradle" -Raw
$id = 'vn.slicevr.main.xrtest'
$version = '1.1.3-g10-3dof'
$name = 'SliceVR-Main-v1.1.3-3DoF'
$label = 'SliceVR G10 3DoF'
$method = 'Run'
$tag = 'p0'
$inputs = @('PixelProbe.java','MainDeviceBuild.cs','Build-Main.ps1','BuildSources.ps1')
if ($Room) {
    . "$PSScriptRoot/RoomAndroid.ps1"
    $label = 'SliceVR G10 6DoF'
    $launcher = Add-RoomAndroidPlugin $android $plugins "$Staging/DeviceBuild" $launcher $label -SeparateProbe
    $id = 'vn.slicevr.main.room'
    $version = '1.1.3-g10-6dof'
    $name = 'SliceVR-Main-v1.1.3-6DoF'
    $method = 'RunRoom'
    $tag = 'mainRoom'
    $inputs += 'RoomAndroid.ps1','RoomManifest.xml','RoomPose.java','RoomPreview.java'
} else {
    $res = "$Staging/DeviceBuild/MainRes".Replace('\','/')
    New-Item -ItemType Directory -Path "$res/values" -Force | Out-Null
    "<resources><string name='app_name'>$label</string></resources>" |
        Set-Content -LiteralPath "$res/values/strings.xml" -Encoding utf8NoBOM
    $launcher += "`nandroid.sourceSets.release.res.srcDir '$res'`n"
}
$launcher.Replace('**APPLICATIONID**',$id).Replace('**VERSIONNAME**',$version).Replace('**VERSIONCODE**','18') |
    Set-Content "$plugins/launcherTemplate.gradle" -Encoding utf8NoBOM

function Invoke-MainUnity([string]$Tag, [string]$Options) {
    $log = "$Staging/$Tag.log"
    $process = Start-Process -WindowStyle Hidden -FilePath "$Editor/Unity.exe" -ArgumentList "-batchmode -nographics -projectPath `"$Staging`" -buildTarget Android $Options -logFile `"$log`"" -PassThru
    $process.WaitForExit()
    Select-String -LiteralPath $log -Pattern '\[MAIN-APK\]|error CS|BuildFailedException|Error building Player' | ForEach-Object { $_.Line }
    if ($process.ExitCode) { throw "Unity lỗi. Xem $log" }
}
if ($Test) {
    Invoke-MainUnity "${tag}tests" "-runTests -testPlatform EditMode -testResults `"$Staging/${tag}tests.xml`""
    [xml]$result = Get-Content "$Staging/${tag}tests.xml" -Raw
    if ($result.'test-run'.result -ne 'Passed') { throw 'EditMode chưa đạt.' }
    Write-Output "EditMode $($result.'test-run'.passed)/$($result.'test-run'.total)"
}
Invoke-MainUnity "${tag}build" "-quit -executeMethod SliceVR.XR.Editor.MainDeviceBuild.$method"
$apk = "$Staging/DeviceBuild/$name.apk"
$info = & "$android/SDK/build-tools/36.0.0/aapt.exe" dump badging $apk
if ($LASTEXITCODE -or !$info[0].Contains("name='$id' versionCode='18' versionName='$version'") -or
    !($info -contains "application-label:'$label'") -or
    !($info -match "native-code: 'arm64-v8a'") -or [bool]($info -match 'android\.permission\.CAMERA') -ne [bool]$Room -or
    $info -match 'android\.permission\.(READ_PHONE_STATE|READ_EXTERNAL_STORAGE|WRITE_EXTERNAL_STORAGE)') {
    throw 'Kiểm tra lại mã gói, kiến trúc và quyền của APK.'
}
$dest = "$root/Builds/Android/01-Main/v1.1.3"
$hash = (Get-FileHash -LiteralPath $apk).Hash
if ((Test-Path -LiteralPath "$dest/$name.apk") -or (Test-Path -LiteralPath "$dest/$name.build.txt")) {
    $dest = "$dest/$($hash.Substring(0, 8))"
}
New-Item -ItemType Directory -Path $dest -Force | Out-Null
Copy-Item -LiteralPath $apk -Destination $dest -Force
@("base=$revision", "scene=Assets/Scenes/Main.unity", "sha256=$hash",
    ($info | Where-Object { $_ -match '^(package|sdkVersion|targetSdkVersion|uses-permission|native-code):' }),
    (Get-FileHash -LiteralPath ($files.FullName + @($inputs | ForEach-Object { "$PSScriptRoot/$_" })) |
        ForEach-Object { "$($_.Hash) $([IO.Path]::GetRelativePath($root, $_.Path))" })) |
    Set-Content "$dest/$name.build.txt"
Write-Output "$dest/$name.apk"
