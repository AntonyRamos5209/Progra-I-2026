@echo off
setlocal
cd /d "%~dp0"
call "%~dp0RESTAURAR_Y_COMPILAR.bat"
if errorlevel 1 exit /b 1
if exist "%~dp0web final.sln" (
  start "" "%~dp0web final.sln"
) else (
  echo No se encontro web final.sln.
  pause
  exit /b 1
)
