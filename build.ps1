param([string]$GameDir = $env:NOBODY_GAME_DIR)

$ErrorActionPreference = 'Stop'
if (-not $GameDir) { throw 'Pass -GameDir or set NOBODY_GAME_DIR.' }

$tests = Join-Path $PSScriptRoot 'tests/NobodyMobileEShop.Tests'
$plugin = Join-Path $PSScriptRoot 'src/NobodyMobileEShop'
dotnet run --project $tests -c Release -p:NuGetAudit=false
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet build $plugin -c Release "-p:GameDir=$GameDir" -p:NuGetAudit=false
exit $LASTEXITCODE
