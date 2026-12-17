# Build a portable ZIP from an explicit list. No user profile or test data.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    & .\src\build.ps1
    $exe = (Resolve-Path .\src\RingLex.exe).Path
    $version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version
    $manifest = [xml](Get-Content -Raw -Encoding UTF8 .\src\app.manifest)
    if ($version.ToString() -ne $manifest.assembly.assemblyIdentity.version) { throw 'Version mismatch.' }
    $name = 'RingLex-' + $version.ToString(2) + '-win64.zip'
    $out = New-Item -ItemType Directory -Path .\dist -Force
    $package = Join-Path $out.FullName $name
    $stage = Join-Path $out.FullName ('stage-' + [guid]::NewGuid().ToString('N'))
    $dir = New-Item -ItemType Directory -Path (Join-Path $stage 'RingLex')
    $files = @($exe, '.\src\words.bin', '.\src\Dictionary-License.txt', '.\docs\使用说明.md', '.\LICENSE', '.\NOTICE.md')
    foreach ($file in $files) { Copy-Item -LiteralPath $file -Destination $dir.FullName }
    Compress-Archive -LiteralPath $dir.FullName -DestinationPath $package -Force
    $verify = Join-Path $stage 'verify'
    Expand-Archive -LiteralPath $package -DestinationPath $verify
    foreach ($file in $files) {
        $copy = Join-Path $verify ('RingLex\' + [IO.Path]::GetFileName($file))
        if ((Get-FileHash -LiteralPath $file).Hash -ne (Get-FileHash -LiteralPath $copy).Hash) { throw "Mismatch in $file" }
    }
    $digest = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash.ToLowerInvariant()
    "$digest  $name" | Set-Content -LiteralPath "$package.sha256" -Encoding ascii
    Write-Output "$name  $digest"
} finally { Pop-Location }
