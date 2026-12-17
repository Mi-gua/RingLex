param([switch]$Check,[switch]$SelectionTest,[switch]$TrayTest,[switch]$LiveTest,[switch]$DefaultKeys,[switch]$ForegroundTest)
$ErrorActionPreference="Stop"
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319"
    $wm = Join-Path $env:SystemRoot "System32\WinMetadata"
    $flags = @('/nologo','/optimize+','/platform:x64','/codepage:65001','/win32icon:signet.ico','/win32manifest:app.manifest','/resource:ashland.jpg,ashland.jpg','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll','/r:System.Security.dll','/r:System.Runtime.dll','/r:System.Runtime.WindowsRuntime.dll','/r:System.Runtime.InteropServices.WindowsRuntime.dll',"/r:$fx\WPF\UIAutomationClient.dll","/r:$fx\WPF\UIAutomationTypes.dll","/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\System.Speech.dll")
    $flags += '/resource:letter-7-0.png,letter.png','/resource:valley.jpg,valley.jpg','/resource:library.jpg,library.jpg','/resource:signet-256.png,signet.png'
    foreach ($m in 'Graphics','Storage','Globalization','Foundation','Media') { $flags += "/r:$wm\Windows.$m.winmd" }
    $sources = 'Core.cs','Dictionary.cs','Layout.cs','Theme.cs','Inlay.cs','Pendant.cs','Options.cs','Reader.cs','Desktop.cs','Ocr.cs','Providers.cs','Selection.cs'
    & "$fx\csc.exe" @flags /target:winexe /out:RingLex.exe @sources
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }
    if ($SelectionTest) {
      & "$fx\csc.exe" @flags /define:SELECTION_TEST /target:exe /out:SelectionTest.exe /main:Ring.SelectionTest @sources SelectionTest.cs
      if ($LASTEXITCODE -ne 0) { throw "Selection test build failed." }
      & .\SelectionTest.exe
      if ($LASTEXITCODE -ne 0) { throw "Selection tests failed." }
    }
    if ($LiveTest) {
      & "$fx\csc.exe" @flags /r:Microsoft.VisualBasic.dll /define:RINGTEST /target:exe /out:LiveTest.exe /main:Ring.LiveTest @sources LiveTest.cs
      if ($LASTEXITCODE -ne 0) { throw "Live test build failed." }
      if ($ForegroundTest) { & .\LiveTest.exe --default --foreground } elseif ($DefaultKeys) { & .\LiveTest.exe --default } else { & .\LiveTest.exe }
      if ($LASTEXITCODE -ne 0) { throw "Live test failed." }
    }
    if ($TrayTest) {
      & "$fx\csc.exe" @flags /target:exe /out:TrayTest.exe /main:Ring.TrayTest @sources TrayTest.cs
      if ($LASTEXITCODE -ne 0) { throw "Tray harness build failed." }
      & .\TrayTest.exe
      if ($LASTEXITCODE -ne 0) { throw "Tray test failed." }
    }
    if ($Check) {
      & "$fx\csc.exe" @flags /define:REVIEW /target:exe /out:Review.exe /main:Ring.Review @sources Review.cs
      if ($LASTEXITCODE -ne 0) { throw "Verification build failed." }
      & .\Review.exe
      if ($LASTEXITCODE -ne 0) { throw "Tests failed." }
    }
} finally { Pop-Location }
