# Monta o Brisa para Windows (precisa do .NET 10 SDK: winget install Microsoft.DotNet.SDK.10).
#   .\windows\montar.ps1            monta em windows\dist\Brisa e abre
#   .\windows\montar.ps1 -SemAbrir  só monta
# O WebView2 (Edge) já vem no Windows 10 e 11.
param([switch]$SemAbrir)
$ErrorActionPreference = 'Stop'
$aqui = Split-Path -Parent $MyInvocation.MyCommand.Path
$saida = Join-Path $aqui 'dist\Brisa'
dotnet publish (Join-Path $aqui 'Brisa\Brisa.csproj') -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o $saida
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Pronto: $saida\Brisa.exe"
if (-not $SemAbrir) { Start-Process (Join-Path $saida 'Brisa.exe') }
