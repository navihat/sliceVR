# PowerShell 7. Build from a disposable copy. Never rewrite scenes or settings in the source project.
param(
    [switch] $Room,
    [string] $Editor = 'C:/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor',
    [string] $Staging
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/BuildSources.ps1"
$source = (Resolve-Path -LiteralPath "$PSScriptRoot/../..").Path
$android = "$Editor/Data/PlaybackEngines/AndroidPlayer"
$templates = "$android/Tools/GradleTemplates"
if (!$Staging) {
    $Staging = Join-Path $env:TEMP ("SliceVR-Duy-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $Staging | Out-Null
    Export-SliceProject $source $Staging
    git -C $source rev-parse HEAD | Set-Content "$Staging/base.txt"
} else {
    $Staging = (Resolve-Path -LiteralPath $Staging).Path
    if ((Split-Path $Staging -Parent) -ne (Resolve-Path $env:TEMP).Path -or
        (Split-Path $Staging -Leaf) -notlike 'SliceVR-*' -or
        !(Test-Path -LiteralPath "$Staging/Assets/Scenes/Sandbox/Duy.unity")) {
        throw 'Chỉ dùng bản sao SliceVR trong thư mục tạm.'
    }
}
if ((Get-Item "$Staging/Assets/TextMesh Pro/Fonts/LiberationSans.ttf").Length -lt 500) { throw 'Thiếu dữ liệu Git LFS.' }
if (Test-Path "$Staging/Assets/Scenes/Editor/MainDeviceBuild.cs") { throw 'Không dùng lại thư mục dựng Main.' }
Copy-SliceSources $source $Staging | Out-Null
Write-Output "Staging $Staging"
$plugins = "$Staging/Assets/Plugins/Android"
$work = "$Staging/DeviceBuild"
New-Item -ItemType Directory -Path $plugins,"$Staging/Assets/Editor",$work -Force | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/DuyDeviceBuild.cs" -Destination "$Staging/Assets/Editor" -Force
$launcher = Get-Content -LiteralPath "$templates/launcherTemplate.gradle" -Raw
if ($Room) {
    if (Test-Path -LiteralPath "$work/SliceVR-Duy-Gallery.apk") { throw 'Cần thư mục riêng cho Room.' }
    $id = 'vn.slicevr.duy.room'
    $name = 'SliceVR-Room'
    $version = '0.2.7-room'
    . "$PSScriptRoot/RoomAndroid.ps1"
    $launcher = Add-RoomAndroidPlugin $android $plugins $work $launcher 'SliceVR Room'
} else {
    if (Test-Path -LiteralPath "$plugins/DuyRoom.aar") { throw 'Dùng bản sao khác cho bản 3DoF.' }
    $id = 'vn.slicevr.duy.lab'
    $name = 'SliceVR-Duy-Gallery'
    $version = '0.1.3-gallery'
}
$code = if ($Room) { '14' } else { '4' }
$launcher.Replace('**APPLICATIONID**',$id).Replace('**VERSIONNAME**',$version).Replace('**VERSIONCODE**',$code) |
    Set-Content -LiteralPath "$plugins/launcherTemplate.gradle" -Encoding utf8NoBOM
$log = "$Staging/$name.log"
$process = Start-Process -WindowStyle Hidden -FilePath "$Editor/Unity.exe" -ArgumentList "-batchmode -nographics -quit -projectPath `"$Staging`" -buildTarget Android -executeMethod DuyDeviceBuild.Run -logFile `"$log`"" -PassThru
$process.WaitForExit()
Select-String -LiteralPath $log -Pattern '\[DUY-APK\]|error CS|BuildFailedException|Error building Player' | ForEach-Object { $_.Line }
if ($process.ExitCode -ne 0) { throw "Lỗi build. Xem $log" }
$apk = "$work/$name.apk"
$package = & "$android/SDK/build-tools/36.0.0/aapt.exe" dump badging $apk
if ($LASTEXITCODE -or !$package[0].Contains("name='$id' versionCode='$code' versionName='$version'") -or
    !($package -match "native-code: 'arm64-v8a'")) { throw 'Mã gói hoặc kiến trúc không đúng.' }
$hasCamera = [bool]($package -match 'android.permission.CAMERA')
if ($hasCamera -ne [bool]$Room) { throw 'Quyền camera không khớp biến thể.' }
if ($Room -and ($package -match 'android\.permission\.(READ_PHONE_STATE|READ_EXTERNAL_STORAGE|WRITE_EXTERNAL_STORAGE)')) {
    throw 'APK Room có quyền điện thoại hoặc bộ nhớ ngoài không cần thiết.'
}
Write-Output $apk
