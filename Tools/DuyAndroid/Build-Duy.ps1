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
    git -C $source archive --format=tar --output="$Staging/source.tar" HEAD Assets Packages ProjectSettings
    if ($LASTEXITCODE) { throw 'Không xuất được bản nền.' }
    tar -xf "$Staging/source.tar" -C $Staging
    if ($LASTEXITCODE) { throw 'Không giải nén được bản nền.' }
    git -C $source rev-parse HEAD | Set-Content "$Staging/base.txt"
} else {
    $Staging = (Resolve-Path -LiteralPath $Staging).Path
    if ((Split-Path $Staging -Parent) -ne (Resolve-Path $env:TEMP).Path -or
        (Split-Path $Staging -Leaf) -notlike 'SliceVR-*' -or
        !(Test-Path -LiteralPath "$Staging/Assets/Scenes/Sandbox/Duy.unity")) {
        throw 'Chỉ dùng bản sao SliceVR trong thư mục tạm.'
    }
}
if ((Get-Item "$Staging/Assets/Plugins/NCalc.dll").Length -lt 500) { throw 'Thiếu dữ liệu Git LFS.' }
if (Test-Path "$Staging/Assets/Scenes/Editor/MainDeviceBuild.cs") { throw 'Không dùng lại thư mục dựng Main.' }
foreach ($module in '_Project/XR','Scenes/Sandbox/Duy') {
    Get-ChildItem -LiteralPath "$source/Assets/$module" -Recurse -File -Filter '*.cs' | ForEach-Object {
        $path = [IO.Path]::GetRelativePath($source,$_.FullName)
        Copy-Item -LiteralPath $_.FullName -Destination "$Staging/$path" -Force
    }
}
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
    $aar = Get-ChildItem -LiteralPath "$env:USERPROFILE/.gradle/caches/modules-2/files-2.1/com.google.ar/core/1.45.0" -Recurse -Filter core-1.45.0.aar | Select-Object -First 1
    if (!$aar) { throw 'Cần ARCore 1.45.0 trong bộ nhớ đệm Gradle.' }
    $java = New-Item -ItemType Directory -Path "$work/RoomJava" -Force
    Push-Location -LiteralPath $java.FullName
    try {
        & "$jdk/jar.exe" xf $aar.FullName classes.jar
        if ($LASTEXITCODE) { throw 'Không đọc được ARCore.' }
        & "$jdk/javac.exe" -encoding UTF-8 -classpath "classes.jar;$android/SDK/platforms/android-36/android.jar" -d . "$PSScriptRoot/RoomPose.java" "$PSScriptRoot/RoomPreview.java" "$PSScriptRoot/PixelProbe.java"
        if ($LASTEXITCODE) { throw 'Lỗi biên dịch Java.' }
        New-Item -ItemType Directory -Path plugin -Force | Out-Null
        Copy-Item -LiteralPath "$PSScriptRoot/RoomManifest.xml" -Destination plugin/AndroidManifest.xml -Force
        & "$jdk/jar.exe" cf plugin/classes.jar vn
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
