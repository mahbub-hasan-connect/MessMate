# Starts MessMate for local development: the API and the web client, each in its own PowerShell window
# that stays open. Run from the repo folder:
#
#   powershell -ExecutionPolicy Bypass -File .\start.ps1
#
# Steps: stop an old API (it locks the build files), bring the database up to date, open the API window
# (http://localhost:5161), open the client window (http://localhost:5173), then open the browser.
# Close a window (or press Ctrl+C in it) to stop that part. .\stop.ps1 stops both.

param(
    # Skip "dotnet ef database update" (faster when no new migration was added).
    [switch]$SkipMigrate
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host '1/4 Stopping an old API if one is running...' -ForegroundColor Cyan
Get-Process MessMate.Api -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

if (-not $SkipMigrate) {
    Write-Host '2/4 Updating the database (dotnet ef database update)...' -ForegroundColor Cyan
    Push-Location $root
    try {
        dotnet ef database update -p src/MessMate.Infrastructure -s src/MessMate.Api
        if ($LASTEXITCODE -ne 0) { throw "dotnet ef database update failed (exit code $LASTEXITCODE)." }
    }
    finally {
        Pop-Location
    }
}
else {
    Write-Host '2/4 Database update skipped.' -ForegroundColor DarkGray
}

Write-Host '3/4 Opening the API window (http://localhost:5161)...' -ForegroundColor Cyan
$apiCommand = "`$Host.UI.RawUI.WindowTitle = 'MessMate API'; Set-Location '$root\src\MessMate.Api'; dotnet run --launch-profile http"
Start-Process powershell -ArgumentList '-NoExit', '-Command', $apiCommand

Write-Host '4/4 Opening the client window (http://localhost:5173)...' -ForegroundColor Cyan
$clientCommand = "`$Host.UI.RawUI.WindowTitle = 'MessMate client'; Set-Location '$root\client'; if (-not (Test-Path node_modules)) { npm install }; npm run dev"
Start-Process powershell -ArgumentList '-NoExit', '-Command', $clientCommand

# Open the browser once the client answers (up to about a minute).
for ($i = 0; $i -lt 60; $i++) {
    if (Get-NetTCPConnection -LocalPort 5173 -State Listen -ErrorAction SilentlyContinue) {
        Start-Process 'http://localhost:5173'
        Write-Host 'MessMate is running: http://localhost:5173' -ForegroundColor Green
        exit 0
    }
    Start-Sleep -Seconds 1
}
Write-Host 'The client did not start within a minute. Look at the "MessMate client" window for the error.' -ForegroundColor Yellow
