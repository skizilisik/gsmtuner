@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo ============================================
echo  GSMTuner - OpenCode oturumu
echo  Klasor: %CD%
echo ============================================
echo.

rem Oturum acmadan once degisiklikleri kaydet (git varsa)
where git >nul 2>nul
if not errorlevel 1 (
  git add -A >nul 2>nul
  git commit -m "Oturum acmadan once otomatik kayit %DATE% %TIME%" >nul 2>nul
  echo Git: degisiklikler kaydedildi.
)

set "OCLI="
where opencode >nul 2>nul
if not errorlevel 1 set "OCLI=opencode"
if not defined OCLI if exist "%LOCALAPPDATA%\Programs\ai.opencode.desktop\resources\opencode-cli.exe" set "OCLI=%LOCALAPPDATA%\Programs\ai.opencode.desktop\resources\opencode-cli.exe"

set "DEVAM=AGENTS.md ve DEV_NOTLARI.md'yi oku, DURUM.md ve git log'a bak, kaldigimiz yerden devam et."
echo %DEVAM%| clip
echo Devam komutu panoya kopyalandi (oturumda Ctrl+V ile yapistir):
echo   %DEVAM%
echo.

if defined OCLI (
  call "%OCLI%"
  exit /b
)

if exist "%LOCALAPPDATA%\Programs\ai.opencode.desktop\OpenCode.exe" (
  echo OpenCode uygulamasi aciliyor...
  start "" "%LOCALAPPDATA%\Programs\ai.opencode.desktop\OpenCode.exe"
  echo.
  echo Uygulamada bu klasoru acin: %CD%
  pause
  exit /b
)

echo OpenCode bulunamadi. Lutfen once OpenCode kurun.
pause
