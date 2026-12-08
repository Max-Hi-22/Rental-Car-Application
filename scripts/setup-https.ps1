$ErrorActionPreference = 'Stop'
$certDir = Join-Path $HOME '.car-rental'
New-Item -ItemType Directory -Force $certDir | Out-Null
& dotnet dev-certs https --trust
if ($LASTEXITCODE -ne 0) { throw 'Unable to trust ASP.NET Core development certificate.' }
& dotnet dev-certs https --export-path (Join-Path $certDir 'localhost.pem') --format Pem --no-password
if ($LASTEXITCODE -ne 0) { throw 'Unable to export ASP.NET Core development certificate.' }
if (-not (Test-Path (Join-Path $certDir 'localhost.key'))) { throw 'Development certificate key missing.' }
Write-Host 'Local HTTPS certificate exported outside repository. Never share the .key file.' -ForegroundColor Green
