@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
    echo .NET 8 SDK or compatible newer SDK is needed to BUILD Knobly.
    echo https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)
set "OUT=%~dp0bin\publish\win-x64"
echo Building Knobly v0.9.1 for Windows x64...
echo First publish may need internet to restore Microsoft runtime packs.
dotnet publish "%~dp0Knobly.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -p:DebugType=None -p:DebugSymbols=false -o "%OUT%"
if errorlevel 1 goto failed
if not exist "%OUT%\Knobly.exe" goto failed
echo.
echo BUILD SUCCEEDED: "%OUT%\Knobly.exe"
echo Exit older Knobly from the tray before opening the new executable.
echo Copy the executable to its permanent folder BEFORE enabling startup.
echo If there are other files in the output folder, retain them alongside it.
explorer.exe "%OUT%"
pause
exit /b 0
:failed
echo.
echo BUILD FAILED. Do not use an executable left by a previous attempt.
echo Send the error output to the developer for troubleshooting.
pause
exit /b 1
