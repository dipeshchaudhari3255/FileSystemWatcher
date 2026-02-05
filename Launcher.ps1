# Launcher.ps1
# Auto-restart the FileSystemWatcher application if it crashes or is closed
# Run this script at Windows startup

$appPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$exePath = Join-Path $appPath "bin\Debug\net451\FileSystemWatcherMerged.exe"

if (-not (Test-Path $exePath)) {
    Write-Host "Error: FileSystemWatcher.exe not found at $exePath"
    exit
}

Write-Host "FileSystemWatcher Launcher Started..."
Write-Host "Application Path: $exePath"
Write-Host "To stop the service, create a file: $([System.IO.Path]::GetTempPath())FileSystemWatcher_STOP.txt"
Write-Host ""

$restartCount = 0

while ($true) {
    try {
        $process = Start-Process -FilePath $exePath -NoNewWindow -PassThru
        Write-Host "FileSystemWatcher started (PID: $($process.Id))"
        
        # Wait for the process to exit
        $process.WaitForExit()
        
        $exitCode = $process.ExitCode
        Write-Host "FileSystemWatcher exited with code: $exitCode"
        
        # Check if stop signal was requested
        $stopFile = Join-Path $([System.IO.Path]::GetTempPath()) "FileSystemWatcher_STOP.txt"
        if (Test-Path $stopFile) {
            Remove-Item $stopFile -Force -ErrorAction SilentlyContinue
            Write-Host "Stop signal detected. Launcher shutting down."
            break
        }
        
        $restartCount++
        $delay = [Math]::Min($restartCount, 5)  # Max 5 second delay
        Write-Host "Restarting in $delay second(s)... (attempt $restartCount)"
        Start-Sleep -Seconds $delay
    }
    catch {
        Write-Host "Error: $_"
        Start-Sleep -Seconds 5
    }
}

Write-Host "Launcher stopped."
