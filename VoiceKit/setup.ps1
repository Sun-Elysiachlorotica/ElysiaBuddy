param([switch]$Gpu, [switch]$DownloadModels)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Push-Location $PSScriptRoot
try {
    $python = Join-Path $PSScriptRoot '.venv\Scripts\python.exe'
    if (!(Test-Path -LiteralPath $python)) {
        & py -3.13 -m venv .venv
        if ($LASTEXITCODE) { throw 'Install x64 Python 3.13 with the Windows launcher.' }
    }
    $packages = @('numpy==2.5.5','sherpa-onnx==2.0.4')
    if ($Gpu) { $packages += 'onnxruntime-gpu[cuda,cudnn]>=1.21,<2' }
    & $python -I -m pip install --only-binary=:all: @packages
    if ($LASTEXITCODE) { throw 'Python package installation failed.' }
    New-Item -ItemType Directory -Force -Path Reference | Out-Null
    $model = 'sherpa-onnx-zipvoice-distill-fp32-zh-en-emilia'
    $vocos = 'vocos_24khz.onnx'
    if ($DownloadModels) {
        $base = 'https://github.com/k2-fsa/sherpa-onnx/releases/download'
        $temp = Join-Path $PSScriptRoot ([guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $temp | Out-Null
        try {
            if (!(Test-Path -LiteralPath $model)) {
                $archive = Join-Path $temp 'model.tar.bz2'
                Invoke-WebRequest -UseBasicParsing "$base/tts-models/$model.tar.bz2" -OutFile $archive
                if ((Get-FileHash $archive).Hash -ne '3b6729d03bf4ba64deeec113048bdbbe55dbc30580b609be76342e0099fd23a8') { throw 'ZipVoice checksum mismatch.' }
                & tar.exe -xf $archive -C $temp
                if ($LASTEXITCODE) { throw 'ZipVoice extraction failed.' }
                Move-Item -LiteralPath (Join-Path $temp $model) -Destination $PSScriptRoot
            }
            if (!(Test-Path -LiteralPath $vocos)) {
                $file = Join-Path $temp $vocos
                Invoke-WebRequest -UseBasicParsing "$base/vocoder-models/$vocos" -OutFile $file
                if ((Get-FileHash $file).Hash -ne 'bcb3b970e384161c4d634f0bb9e999ff1c471b34c9bc0b1049a5014065ed3cc0') { throw 'Vocos checksum mismatch.' }
                Move-Item -LiteralPath $file -Destination $PSScriptRoot
            }
        } finally {
            if ((Split-Path -Parent (Resolve-Path -LiteralPath $temp).Path) -eq $PSScriptRoot) {
                Remove-Item -LiteralPath $temp -Recurse -Force
            }
        }
    }
    if ((Test-Path -LiteralPath $model) -and (Test-Path -LiteralPath $vocos)) {
        & $python -I speak.py check
        if ($LASTEXITCODE) { throw 'CPU model check failed.' }
    } else {
        Write-Host 'Run setup.ps1 -DownloadModels to install the base models.'
    }
} finally { Pop-Location }
