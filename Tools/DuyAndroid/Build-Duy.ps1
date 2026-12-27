# PowerShell 7. Build from a disposable copy. Never rewrite scenes or settings in the source project.
param(
    [switch] $Room,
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
if ($Room) {
    $id = 'vn.slicevr.duy.room'
    $name = 'SliceVR-Room'
    $version = '0.1.5-room'
    $aar = Get-ChildItem -LiteralPath "$env:USERPROFILE/.gradle/caches/modules-2/files-2.1/com.google.ar/core/1.45.0" -Recurse -Filter core-1.45.0.aar | Select-Object -First 1
    if (!$aar) { throw 'Cần ARCore 1.45.0 trong bộ nhớ đệm Gradle.' }
    $java = New-Item -ItemType Directory -Path "$work/RoomJava" -Force
    Push-Location -LiteralPath $java.FullName
    try {
        & "$jdk/jar.exe" xf $aar.FullName classes.jar
        if ($LASTEXITCODE) { throw 'Không đọc được ARCore.' }
        & "$jdk/javac.exe" -encoding UTF-8 -classpath "classes.jar;$android/SDK/platforms/android-36/android.jar" -d . "$PSScriptRoot/RoomPose.java" "$PSScriptRoot/RoomPreview.java"
        if ($LASTEXITCODE) { throw 'Lỗi biên dịch Java.' }
        New-Item -ItemType Directory -Path plugin -Force | Out-Null
        Copy-Item -LiteralPath "$PSScriptRoot/AndroidManifest.xml" -Destination plugin -Force
        & "$jdk/jar.exe" cf plugin/classes.jar vn/slicevr/tracking/RoomPose.class vn/slicevr/tracking/RoomPreview.class
        if ($LASTEXITCODE) { throw 'Không tạo được JAR.' }
        & "$jdk/jar.exe" cf "$plugins/DuyRoom.aar" -C plugin .
        if ($LASTEXITCODE) { throw 'Không tạo được AAR.' }
    } finally { Pop-Location }
    $main = Get-Content -LiteralPath "$templates/mainTemplate.gradle" -Raw
    $main.Replace('**DEPS**',"    implementation 'com.google.ar:core:1.45.0'`n**DEPS**") |
        Set-Content -LiteralPath "$plugins/mainTemplate.gradle" -Encoding utf8NoBOM
    $res = "$work/RoomRes".Replace('\','/')
    New-Item -ItemType Directory -Path "$res/values" -Force | Out-Null
    '<resources><string name="app_name">SliceVR Room</string></resources>' |
        Set-Content -LiteralPath "$res/values/strings.xml" -Encoding utf8NoBOM
    $launcher += "`nandroid.sourceSets.release.res.srcDir '$res'`n"
    $launcher = $launcher.Replace('**MINSDK**','27')
} else {
    if (Test-Path -LiteralPath "$plugins/DuyRoom.aar") { throw 'Dùng bản sao khác cho bản 3DoF.' }
    $id = 'vn.slicevr.duy.lab'
    $name = 'SliceVR-Duy-Gallery'
    $version = '0.1.3-gallery'
}
$code = if ($Room) { '6' } else { '4' }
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
