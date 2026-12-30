# Hai bản Room dùng chung camera, ARCore và manifest. Main đã có PixelProbe.jar.
function Add-RoomAndroidPlugin {
    param(
        [string]$Android, [string]$Plugins, [string]$Work,
        [string]$Launcher, [string]$AppName, [switch]$SeparateProbe
    )
    $jdk = "$Android/OpenJDK/bin"
    $templates = "$Android/Tools/GradleTemplates"
    $aar = Get-ChildItem -LiteralPath "$env:USERPROFILE/.gradle/caches/modules-2/files-2.1/com.google.ar/core/1.45.0" -Recurse -Filter core-1.45.0.aar | Select-Object -First 1
    if (!$aar) { throw 'Cần ARCore 1.45.0 trong bộ nhớ đệm Gradle.' }
    $java = New-Item -ItemType Directory -Path "$work/RoomJava" -Force
    Push-Location -LiteralPath $java.FullName
    try {
        & "$jdk/jar.exe" xf $aar.FullName classes.jar
        if ($LASTEXITCODE) { throw 'Không đọc được ARCore.' }
        $sources = @("$PSScriptRoot/RoomPose.java", "$PSScriptRoot/RoomPreview.java")
        if (!$SeparateProbe) { $sources += "$PSScriptRoot/PixelProbe.java" }
        & "$jdk/javac.exe" -encoding UTF-8 -classpath "classes.jar;$android/SDK/platforms/android-36/android.jar" -d . @sources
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
    "<resources><string name='app_name'>$AppName</string></resources>" |
        Set-Content -LiteralPath "$res/values/strings.xml" -Encoding utf8NoBOM
    $launcher += "`nandroid.sourceSets.release.res.srcDir '$res'`n"
    return $launcher.Replace('**MINSDK**','27')
}
