@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo ==========================================
echo VetCare - Veteriner Klinik Sistemi
echo ==========================================
dotnet --list-sdks | findstr /B "10." >nul
if errorlevel 1 (
  echo .NET 10 SDK bulunamadi. Lutfen .NET 10 SDK kurun:
  echo https://dotnet.microsoft.com/download/dotnet/10.0
  pause
  exit /b 1
)
echo Paketler yukleniyor...
dotnet restore
if errorlevel 1 (echo Paket yukleme basarisiz. & pause & exit /b 1)
echo Uygulama baslatiliyor...
dotnet run
pause
