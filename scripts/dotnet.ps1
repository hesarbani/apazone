$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$local=Join-Path $root '.local/dotnet/dotnet.exe'
if(Test-Path -LiteralPath $local){$env:DOTNET_ROOT=Split-Path $local -Parent;$env:PATH="$env:DOTNET_ROOT;$env:PATH";& $local @args;exit $LASTEXITCODE}
$dotnet=Get-Command dotnet -ErrorAction Stop
& $dotnet.Source @args
exit $LASTEXITCODE