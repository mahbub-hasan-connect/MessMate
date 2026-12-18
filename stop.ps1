# Stops what start.ps1 started: the MessMate API and the Vite dev server on port 5173.
#
#   powershell -ExecutionPolicy Bypass -File .\stop.ps1

Get-Process MessMate.Api -ErrorAction SilentlyContinue | Stop-Process -Force
Get-NetTCPConnection -LocalPort 5173 -State Listen -ErrorAction SilentlyContinue |
    ForEach-Object { Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue }
Write-Host 'MessMate API and client stopped. Their windows can be closed.' -ForegroundColor Green
