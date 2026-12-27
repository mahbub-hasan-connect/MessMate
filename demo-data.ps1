# Fills your local MessMate database with made-up messes, so every page has something to show. Your own accounts
# and messes are not touched. Run from the repo folder (the app may be running or not):
#
#   powershell -ExecutionPolicy Bypass -File .\demo-data.ps1            adds the demo data and lists the logins
#   powershell -ExecutionPolicy Bypass -File .\demo-data.ps1 -Remove    deletes only the demo data (asks first)
#
# It works only with a database on this computer.

param(
    [switch]$Remove
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'tools\MessMate.DemoData'
$api = Join-Path $PSScriptRoot 'src\MessMate.Api'

if ($Remove) {
    dotnet run --project $project -- $api --remove
}
else {
    dotnet run --project $project -- $api
}
exit $LASTEXITCODE
