param([switch]$Stage)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$app=Join-Path $root 'ElysiaVoice/ElysiaBuddy'
$f="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319"
$target=if($Stage){Join-Path $app 'CheckUI.exe'}else{Join-Path $app 'ElysiaChat.exe'}
$boot=if($Stage){Join-Path $PSScriptRoot '../测试/启动测试.exe'}else{Join-Path $root '启动爱莉.exe'}
Push-Location -LiteralPath $PSScriptRoot
try {
 $files=Get-ChildItem -File -Filter '*.cs' |Where-Object Name -ne 'StartPet.cs' |ForEach-Object FullName
 & "$f/csc.exe" /nologo /target:winexe /win32icon:"$app/Letter.ico" /out:"$target" /reference:System.Net.Http.dll /reference:System.Web.Extensions.dll /reference:System.Security.dll /reference:"$app/Hardcodet.NotifyIcon.Wpf.dll" /reference:System.Xaml.dll /reference:"$f/WPF/WindowsBase.dll" /reference:"$f/WPF/PresentationCore.dll" /reference:"$f/WPF/PresentationFramework.dll" /reference:"$f/WPF/System.Speech.dll" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /resource:LetterMenu.xaml,LetterMenu.xaml $files
 if($LASTEXITCODE -ne 0){throw '桌宠编译失败'}
 & "$f/csc.exe" /nologo /target:winexe /win32icon:"$app/Letter.ico" /out:"$boot" /reference:System.Windows.Forms.dll StartPet.cs
 if($LASTEXITCODE -ne 0){throw '启动器编译失败'}
} finally { Pop-Location }

