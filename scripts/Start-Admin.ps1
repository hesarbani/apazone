param([int]$Port=3200,[string]$ApiOrigin='http://127.0.0.1:5205',[string]$NodePath='node')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$env:NODE_ENV='production'
$env:APAZONE_ADMIN_ONLY='true'
# API_ORIGIN is resolved by next.config.ts at BUILD time; pass it when building as well.
$env:API_ORIGIN=$ApiOrigin
Push-Location (Join-Path $root 'apazone')
try { & $NodePath 'node_modules/next/dist/bin/next' start --hostname 127.0.0.1 --port $Port;exit $LASTEXITCODE } finally { Pop-Location }