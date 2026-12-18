@echo off
REM Builds a self-contained single-file Windows exe. Run this from a cmd/PowerShell
REM prompt on your Windows PC (requires the .NET 8 SDK: https://dotnet.microsoft.com/download).
setlocal

set CONFIG=Release
set OUTDIR=dist

dotnet publish src\ZzzModLauncher\ZzzModLauncher.csproj ^
  -c %CONFIG% ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -o %OUTDIR%

if %ERRORLEVEL% NEQ 0 (
  echo Build failed.
  exit /b %ERRORLEVEL%
)

echo.
echo Build output: %OUTDIR%\ZzzModLauncher.exe
endlocal
