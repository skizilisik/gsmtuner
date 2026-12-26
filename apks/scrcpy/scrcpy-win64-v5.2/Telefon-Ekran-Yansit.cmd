@echo off
setlocal
cd /d "%~dp0"
title Telefon Ekran Yansit
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Telefon-Ekran-Yansit.ps1"
endlocal
