@echo off
setlocal
cd /d "%~dp0ElysiaVoice\Natural" || exit /b 1
set "PY=%LOCALAPPDATA%\Programs\Python\Python313\python.exe"
if exist "%PY%" (
  "%PY%" -I install.py
) else (
  py -3.13 -I install.py
)
if errorlevel 1 (
  echo Installation failed. Check the messages above and retry.
  pause
  exit /b 1
)
pause
