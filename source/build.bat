@echo off
cd /d "%~dp0"
dotnet publish -r win-x64 -c Release --self-contained false -p:PublishSingleFile=true -o "%~dp0..\"
if errorlevel 1 (
  echo.
  echo BUILD NIJE USPIO. Ako nemas .NET SDK, skini ga sa:
  echo   https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
echo.
echo Gotovo. Novi exe je u outreach-app\OutreachTracker.exe
pause
