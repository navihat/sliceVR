# PowerShell 7. Build from a disposable copy. Never rewrite scenes or settings in the source project.
param(
    [string] $Editor = 'C:/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor',
    [string] $Staging
)
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath "$PSScriptRoot/../..").Path
$android = "$Editor/Data/PlaybackEngines/AndroidPlayer"
$jdk = "$android/OpenJDK/bin"
$templates = "$android/Tools/GradleTemplates"
if (!$Staging) {
    $Staging = Join-Path $env:TEMP ("SliceVR-Duy-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $Staging | Out-Null
    foreach ($folder in 'Assets','Packages','ProjectSettings') {
        Copy-Item -LiteralPath "$source/$folder" -Destination $Staging -Recurse
    }
} else {
    $Staging = (Resolve-Path -LiteralPath $Staging).Path
    if ((Split-Path $Staging -Parent) -ne (Resolve-Path $env:TEMP).Path -or
        (Split-Path $Staging -Leaf) -notlike 'SliceVR-*' -or
        !(Test-Path -LiteralPath "$Staging/Assets/Scenes/Sandbox/Duy.unity")) {
        throw 'Chỉ dùng bản sao SliceVR trong thư mục tạm.'
    }
    Copy-Item -LiteralPath "$source/Assets/_Project","$source/Assets/Scenes" -Destination "$Staging/Assets" -Recurse -Force
}
Write-Output "Staging $Staging"
$plugins = "$Staging/Assets/Plugins/Android"
$work = "$Staging/DeviceBuild"
New-Item -ItemType Directory -Path $plugins,"$Staging/Assets/Editor",$work -Force | Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/DuyDeviceBuild.cs" -Destination "$Staging/Assets/Editor" -Force
$launcher = Get-Content -LiteralPath "$templates/launcherTemplate.gradle" -Raw
$id = 'vn.slicevr.duy.lab'
$name = 'SliceVR-Duy-Gallery'
$version = '0.1.3-gallery'
$code = '4'
$launcher.Replace('**APPLICATIONID**',$id).Replace('**VERSIONNAME**',$version).Replace('**VERSIONCODE**',$code) |
    Set-Content -LiteralPath "$plugins/launcherTemplate.gradle" -Encoding utf8NoBOM
$log = "$Staging/$name.log"
$process = Start-Process -WindowStyle Hidden -FilePath "$Editor/Unity.exe" -ArgumentList "-batchmode -nographics -quit -projectPath `"$Staging`" -buildTarget Android -executeMethod DuyDeviceBuild.Run -logFile `"$log`"" -PassThru
$process.WaitForExit()
Select-String -LiteralPath $log -Pattern '\[DUY-APK\]|error CS|BuildFailedException|Error building Player' | ForEach-Object { $_.Line }
if ($process.ExitCode -ne 0) { throw "Lỗi build. Xem $log" }
$apk = "$work/$name.apk"
$package = & "$android/SDK/build-tools/36.0.0/aapt.exe" dump badging $apk | Select-Object -First 1
if (!$package.Contains("name='$id'")) { throw 'Mã gói không đúng.' }
Write-Output $apk
