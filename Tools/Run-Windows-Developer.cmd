@echo off
setlocal
set "IFLIFE_DEV_DIR=%~dp0..\Builds\Windows"
set "IFLIFE_DEV_EXE=%IFLIFE_DEV_DIR%\IF LIFE.exe"
if not exist "%IFLIFE_DEV_EXE%" (
    echo Build IF LIFE to Builds\Windows first.
    pause
    exit /b 1
)
set "IFLIFE_DEV_FLAG=-dev-ending"
if /I "%~1"=="-dev-tools" set "IFLIFE_DEV_FLAG=-dev-tools"
start "" /d "%IFLIFE_DEV_DIR%" "%IFLIFE_DEV_EXE%" %IFLIFE_DEV_FLAG%
