# Scene và prefab lấy từ Git. Mã C# và GUID đi theo bố cục hiện tại, kể cả trước khi commit.
$script:SliceModules = @('Assets/_Project/Core', 'Assets/_Project/XR', 'Assets/_Project/UI', 'Assets/Scenes/Sandbox/Duy')

function Export-SliceProject([string]$Root, [string]$Staging) {
    $exclude = foreach ($module in $script:SliceModules) {
        ":(exclude)$module/*.cs"
        ":(exclude)$module/*.cs.meta"
    }
    git -C $Root archive --format=tar --output="$Staging/source.tar" HEAD Assets Packages ProjectSettings @exclude
    if ($LASTEXITCODE) { throw 'Không xuất được bản nền.' }
    tar -xf "$Staging/source.tar" -C $Staging
    if ($LASTEXITCODE) { throw 'Không giải nén được dự án.' }
}

function Copy-SliceSources([string]$Root, [string]$Staging) {
    foreach ($module in $script:SliceModules) {
        # Không trộn bản dựng cũ còn script ở đường dẫn trước khi chuyển thư mục.
        if (Test-Path -LiteralPath "$Staging/$module") {
            foreach ($old in Get-ChildItem -LiteralPath "$Staging/$module" -Recurse -File -Filter '*.cs') {
                $rel = [IO.Path]::GetRelativePath($Staging, $old.FullName)
                if (!(Test-Path -LiteralPath "$Root/$rel")) { throw "Bản dựng còn $rel. Hãy dùng thư mục tạm mới." }
            }
        }
        foreach ($file in Get-ChildItem -LiteralPath "$Root/$module" -Recurse -File -Filter '*.cs') {
            $rel = [IO.Path]::GetRelativePath($Root, $file.FullName)
            $target = Join-Path $Staging $rel
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $target -Force
            if (Test-Path -LiteralPath "$Root/$rel.meta") {
                Copy-Item -LiteralPath "$Root/$rel.meta" -Destination "$target.meta" -Force
            }
            $file
        }
    }
}
