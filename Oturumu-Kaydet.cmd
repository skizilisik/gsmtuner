@echo off
chcp 65001 >nul
cd /d "%~dp0"
where git >nul 2>nul
if errorlevel 1 (
  echo Git bulunamadi. Once Git for Windows kurun.
  pause
  exit /b 1
)
echo Degisiklikler kaydediliyor...
git add -A
git commit -m "Oturum kaydi %DATE% %TIME%"
echo.
echo Son kayitlar:
git log --oneline -5
echo.
pause
