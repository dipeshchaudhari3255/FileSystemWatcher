# SetupStartup.ps1
# Run this as Administrator to add FileSystemWatcher to Windows Startup

param(
    [ValidateSet("install", "uninstall", "status")]
    [string]$Action = "install"
)

# Get the script directory
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$launcherPath = Join-Path $scriptPath "Launcher.bat"

# Windows startup folder
$startupFolder = "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Startup"
$startupLink = Join-Path $startupFolder "FileSystemWatcher.lnk"

function Install-Startup {
    Write-Host "📌 Installing FileSystemWatcher to Windows Startup..."
    
    # Verify Launcher.bat exists
    if (-not (Test-Path $launcherPath)) {
        Write-Host "❌ Error: Launcher.bat not found at $launcherPath"
        return $false
    }
    
    # Create shortcut
    $WshShell = New-Object -ComObject WScript.Shell
    $Shortcut = $WshShell.CreateShortcut($startupLink)
    $Shortcut.TargetPath = $launcherPath
    $Shortcut.WorkingDirectory = $scriptPath
    $Shortcut.WindowStyle = 1  # Normal window
    $Shortcut.Description = "FileSystemWatcher Auto-Restart Launcher"
    $Shortcut.Save()
    
    Write-Host "✅ FileSystemWatcher installed to Startup!"
    Write-Host "   📁 Shortcut: $startupLink"
    Write-Host "   🎯 Will auto-start on next Windows restart"
    return $true
}

function Uninstall-Startup {
    Write-Host "🗑️  Removing FileSystemWatcher from Windows Startup..."
    
    if (Test-Path $startupLink) {
        Remove-Item $startupLink -Force
        Write-Host "✅ FileSystemWatcher removed from Startup!"
    }
    else {
        Write-Host "⚠️  Shortcut not found: $startupLink"
    }
}

function Get-Status {
    Write-Host "📋 FileSystemWatcher Startup Status:"
    Write-Host ""
    Write-Host "Launcher Script: $launcherPath"
    Write-Host "Startup Shortcut: $startupLink"
    Write-Host ""
    
    if (Test-Path $startupLink) {
        Write-Host "✅ Status: INSTALLED (will auto-start on Windows restart)"
    }
    else {
        Write-Host "❌ Status: NOT INSTALLED"
    }
    
    Write-Host ""
    Write-Host "📌 To stop the service when it's running:"
    Write-Host "   Create an empty file at: $([System.IO.Path]::GetTempPath())FileSystemWatcher_STOP.txt"
    Write-Host "   Or type 'STOP' in the running application console"
}

# Check if running as administrator
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "⚠️  Warning: This script requires Administrator privileges!"
    Write-Host ""
    Write-Host "Please run PowerShell as Administrator and execute:"
    Write-Host "  Set-ExecutionPolicy -ExecutionPolicy Bypass -Scope Process"
    Write-Host "  & '$($MyInvocation.MyCommand.Path)' -Action $Action"
    exit
}

switch ($Action.ToLower()) {
    "install" { Install-Startup }
    "uninstall" { Uninstall-Startup }
    "status" { Get-Status }
    default { Get-Status }
}
