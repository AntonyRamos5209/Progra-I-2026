@echo off
setlocal EnableExtensions
pushd "%~dp0"
title WEB FINAL - Preparar y compilar

cls
echo ==============================================================
echo WEB FINAL - PREPARACION DE VISUAL STUDIO Y COMPILACION
echo ==============================================================
echo.
if not exist "PaginaWebOficial.csproj" (
  echo ERROR: Abre este archivo desde la carpeta que contiene PaginaWebOficial.csproj.
  goto error
)
where dotnet >nul 2>&1
if errorlevel 1 (
  echo ERROR: No se encontro dotnet. Instala el SDK de .NET 10.
  goto error
)
echo SDK instalados:
dotnet --list-sdks
dotnet --list-sdks | findstr /R /C:"^10\." >nul
if errorlevel 1 (
  echo ERROR: Falta el SDK de .NET 10.
  goto error
)
echo.
echo [1/5] Quitando solo la marca de descarga de los archivos del proyecto...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Get-ChildItem -LiteralPath '%CD%' -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue"
echo Esta operacion no desactiva ni modifica Windows App Control, WDAC o AppLocker.
echo.
echo [2/5] Cerrando temporales anteriores...
if exist "bin" rmdir /s /q "bin"
if exist "obj" rmdir /s /q "obj"
if exist ".vs" rmdir /s /q ".vs"
echo.
echo [3/5] Restaurando NuGet...
dotnet restore "PaginaWebOficial.csproj" --configfile "NuGet.Config" --force --verbosity minimal
if errorlevel 1 goto error
if not exist "obj\project.assets.json" (
  echo ERROR: No se genero obj\project.assets.json.
  goto error
)
echo.
echo [4/5] Compilando Debug...
dotnet build "PaginaWebOficial.csproj" --no-restore --configuration Debug
if errorlevel 1 goto error
set "DLL=%CD%\bin\Debug\net10.0\PaginaWebOficial.dll"
if not exist "%DLL%" (
  echo ERROR: La compilacion no produjo la DLL esperada.
  goto error
)
echo.
echo [5/5] Verificando archivo compilado...
certutil -hashfile "%DLL%" SHA256
echo.
echo COMPILACION MSBUILD COMPLETADA.
echo.
echo IMPORTANTE: compilar correctamente no garantiza que Windows permita cargar la DLL.
echo Si aparece 0x800711C7, ejecuta DIAGNOSTICAR_BLOQUEO_WINDOWS.bat.
echo Ese bloqueo requiere una regla autorizada por el administrador o un entorno permitido.
echo No desactives App Control, Smart App Control ni las politicas del equipo.
popd
pause
exit /b 0
:error
echo.
echo No se pudo terminar la restauracion o compilacion.
echo Consulta el primer error mostrado y ejecuta DIAGNOSTICAR_BLOQUEO_WINDOWS.bat.
popd
pause
exit /b 1
