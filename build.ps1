param([switch]$Test,[switch]$Preview)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (!(Test-Path $csc)) { throw 'Requires Windows x64 with .NET Framework 4.8 and WPF.' }
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$src = Get-ChildItem (Join-Path $PSScriptRoot 'src') -File -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName
$flags = @('/nologo','/optimize+','/platform:x64','/codepage:65001','/utf8output',
  '/reference:System.Web.Extensions.dll','/reference:System.Security.dll','/reference:System.Net.Http.dll',
  '/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.Xaml.dll')
foreach ($asm in 'WindowsBase','PresentationCore','PresentationFramework','System.Speech') {
    $flags += "/reference:$framework\WPF\$asm.dll"
}
$flags += "/resource:$PSScriptRoot\src\LetterMenu.xaml,LetterMenu.xaml"
Push-Location $out
try {
    & $csc @flags /target:winexe /out:IconMaker.exe @src
    if ($LASTEXITCODE) { throw 'Icon helper compilation failed.' }
    $helper = Start-Process -FilePath "$out\IconMaker.exe" -ArgumentList icon -WorkingDirectory $out -WindowStyle Hidden -PassThru -Wait
    if ($helper.ExitCode -ne 0 -or !(Test-Path Letter.ico)) { throw 'Icon generation failed.' }
    & $csc @flags /target:winexe /out:ElysiaBuddy.exe /win32icon:Letter.ico @src
    if ($LASTEXITCODE) { throw 'Build failed. Exit any running copy before building.' }
    Copy-Item "$PSScriptRoot\src\App.config" "$out\ElysiaBuddy.exe.config" -Force
    $kit = Join-Path $out 'VoiceKit'
    New-Item -ItemType Directory -Force -Path $kit | Out-Null
    foreach ($file in 'speak.py','gpu_voice.py','smooth.py','setup.ps1') {
        Copy-Item "$PSScriptRoot\VoiceKit\$file" $kit -Force
    }
    if ($Test -or $Preview) {
        & $csc @flags /target:exe /main:Checks /out:Checks.exe @src "$PSScriptRoot\tests\Checks.cs"
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        Copy-Item "$PSScriptRoot\src\App.config" "$out\Checks.exe.config" -Force
        if ($Preview) { & .\Checks.exe preview } else { & .\Checks.exe }
        if ($LASTEXITCODE) { throw 'Checks failed.' }
    }
    Write-Host "Built $out\ElysiaBuddy.exe"
} finally { Pop-Location }
