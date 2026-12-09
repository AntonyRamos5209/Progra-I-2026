@echo off
setlocal
pushd "%~dp0"
title Diagnostico de Windows - Web Final
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0DIAGNOSTICAR_BLOQUEO_WINDOWS.ps1"
echo.
echo El informe no modifica politicas ni desactiva protecciones.
popd
pause
