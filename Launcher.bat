@echo off
REM Launcher.bat - Starts the FileSystemWatcher with auto-restart capability

setlocal enabledelayedexpansion

REM Get the script directory
set SCRIPT_DIR=%~dp0

REM Build the path to Launcher.ps1
set PS_SCRIPT=%SCRIPT_DIR%Launcher.ps1

REM Run the PowerShell script with auto-restart
powershell -NoProfile -ExecutionPolicy Bypass -File "%PS_SCRIPT%"

pause
