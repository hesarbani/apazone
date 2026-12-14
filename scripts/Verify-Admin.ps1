param([switch]$WebSmoke,[string]$NodePath='node',[string]$AdminOrigin='http://127.0.0.1:3200')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
 & "$PSScriptRoot/dotnet.ps1" run --project API/Tests/Apazone.Tests.csproj;if($LASTEXITCODE){throw 'Foundation checks failed'}
 & "$PSScriptRoot/dotnet.ps1" run --project API/AdminTests/Apazone.AdminTests.csproj;if($LASTEXITCODE){throw 'Admin security checks failed'}
 Push-Location apazone
 try {
  & $NodePath node_modules/typescript/bin/tsc --noEmit;if($LASTEXITCODE){throw 'Typecheck failed'}
  & $NodePath node_modules/prettier/bin/prettier.cjs --check src next.config.ts package.json tsconfig.json;if($LASTEXITCODE){throw 'Format check failed'}
  & $NodePath node_modules/next/dist/bin/next build --webpack;if($LASTEXITCODE){throw 'Web build failed'}
 } finally { Pop-Location }
 if($WebSmoke){$env:APAZONE_ADMIN_ORIGIN=$AdminOrigin;& $NodePath API/Tests/admin-web-smoke.mjs;if($LASTEXITCODE){throw 'Web smoke checks failed'}}
} finally { Pop-Location }