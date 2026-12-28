@echo off
cd /d "%~dp0ElysiaVoice\Realtime" || exit /b 1
set "PY=%LOCALAPPDATA%\Programs\Python\Python313\python.exe"
if exist "%PY%" (
 "%PY%" -I host.py
) else (
 py -3.13 -I host.py
)
if errorlevel 1 pause
