@echo off
setlocal
title The Final Era - RunUO T2A Server

rem ANSI colors (Windows 10+ console)
for /F "delims=#" %%E in ('"prompt #$E# & for %%a in (1) do rem"') do set "ESC=%%E"
set "C0=%ESC%[0m"
set "DIM=%ESC%[38;2;96;96;96m"
set "ACC=%ESC%[38;2;255;255;255m"
set "KEY=%ESC%[38;2;200;200;200m"
set "OK=%ESC%[38;2;255;255;255m"
set "BAD=%ESC%[38;2;235;48;72m"
set "WRN=%ESC%[38;2;200;200;200m"
set "ORG=%ESC%[38;2;255;255;255m"
set "MAG=%ESC%[38;2;170;170;170m"

set "ROOT=%~dp0"
set "CONFIG=Release"
set "OUTDIR=%ROOT%Distribution\%CONFIG%"
set "DATAPATH=C:\Users\alber\OneDrive\Desktop\7.0.20.0"

cls
echo.
echo  %DIM%+--------------------------------------------------+%C0%
echo  %DIM%^|%C0%  %ORG%Fizzle%C0% %MAG%PvP%C0%  %DIM%-%C0%  RunUO  %DIM%-%C0%  The Second Age (T2A)   %DIM%^|%C0%
echo  %DIM%+--------------------------------------------------+%C0%
echo  %DIM%.%C0% %KEY%Data path%C0%%DIM%:%C0% %DATAPATH%
echo.

where dotnet >nul 2>&1
if errorlevel 1 (
    echo %BAD%[ERROR]%C0% .NET SDK not found. Install the .NET 8 SDK from:
    echo         https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

if not exist "%DATAPATH%" (
    echo %WRN%[WARN]%C0% UO data folder not found: %DATAPATH%
    echo        The server needs the client MUL/UOP files there.
    echo.
)

rem Older builds put assemblies in Distribution\<Config>\ but Data\ and Scripts\
rem in Distribution\<Config>\net8.0\. Remove the stale folder so the server
rem cannot pick up a half-populated copy.
if exist "%OUTDIR%\net8.0" (
    echo %DIM%[i]%C0% Removing stale build folder %OUTDIR%\net8.0
    rmdir /s /q "%OUTDIR%\net8.0"
)

echo %ACC%[1/2]%C0% Building...
dotnet build "%ROOT%RunUO.sln" -c %CONFIG% -v minimal --nologo
if errorlevel 1 (
    echo.
    echo %BAD%[ERROR]%C0% Build failed.
    pause
    exit /b 1
)

if not exist "%OUTDIR%\RunUO.dll" (
    echo %BAD%[ERROR]%C0% Build output not found in %OUTDIR%
    pause
    exit /b 1
)

rem Data\ must sit next to RunUO.dll: Core.BaseDirectory is the assembly folder,
rem and bodyTable.cfg is loaded from there. Without it every Body.IsHuman check
rem returns false, which silently breaks paperdolls, equipment and hair.
if not exist "%OUTDIR%\Data\bodyTable.cfg" (
    echo.
    echo %BAD%[ERROR]%C0% %OUTDIR%\Data\bodyTable.cfg is missing.
    echo         Data must be in the same folder as RunUO.dll.
    pause
    exit /b 1
)

rem Everything the server writes lives in the top-level Saves folder:
rem   Saves\World    live world save (Mobiles, Items, Accounts, ...)
rem   Saves\Backups  automatic + crash backups
rem   Saves\Logs     command logs, crash reports, spawn logs
set "SAVES=%ROOT%Saves"
if not exist "%SAVES%\World"   mkdir "%SAVES%\World"
if not exist "%SAVES%\Backups" mkdir "%SAVES%\Backups"
if not exist "%SAVES%\Logs"    mkdir "%SAVES%\Logs"

rem One-time move of files older builds left in the build folder.
if exist "%OUTDIR%\Saves" (
    if exist "%SAVES%\World\Mobiles\Mobiles.bin" (
        echo %WRN%[WARN]%C0% Old saves found in %OUTDIR%\Saves but %SAVES%\World already has a save.
        echo        Leaving the old folder alone. Delete it once you've checked it.
    ) else (
        echo %DIM%[i]%C0% Moving saves to %SAVES%\World
        robocopy "%OUTDIR%\Saves" "%SAVES%\World" /E /MOVE /NFL /NDL /NJH /NJS /NP >nul
    )
)
if exist "%OUTDIR%\Backups" (
    echo %DIM%[i]%C0% Moving backups to %SAVES%\Backups
    robocopy "%OUTDIR%\Backups" "%SAVES%\Backups" /E /MOVE /NFL /NDL /NJH /NJS /NP >nul
)
if exist "%OUTDIR%\Logs" (
    echo %DIM%[i]%C0% Moving logs to %SAVES%\Logs
    robocopy "%OUTDIR%\Logs" "%SAVES%\Logs" /E /MOVE /NFL /NDL /NJH /NJS /NP >nul
)
for %%F in ("%OUTDIR%\*.log") do move /y "%%F" "%SAVES%\Logs\" >nul

echo.
echo %OK%[2/2]%C0% Starting server...
echo.

:run
pushd "%OUTDIR%"
dotnet "%OUTDIR%\RunUO.dll" %*
set "EXITCODE=%ERRORLEVEL%"
popd

if "%EXITCODE%"=="0" goto done

echo.
echo %WRN%Server exited with code %EXITCODE%.%C0%
choice /c YN /m "Restart the server"
if errorlevel 2 goto done
goto run

:done
echo.
echo %DIM%Server stopped.%C0%
pause
endlocal
