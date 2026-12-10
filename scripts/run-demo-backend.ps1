[CmdletBinding()]
param([string]$Server = '.\SQLEXPRESS', [switch]$UseSmtp, [switch]$UseVnPay, [switch]$EnableTripSimulation)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Server) -or $Server.Contains(';')) { throw 'Invalid SQL Server instance.' }
$root = Split-Path -Parent $PSScriptRoot
$env:ConnectionStrings__CarRentalDb = "Server=$Server;Database=CarRental_Demo;Trusted_Connection=True;TrustServerCertificate=True;"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:VnPay__EnableLocalSimulation = if ($UseVnPay) { 'false' } else { 'true' }
Write-Host ('MRcar online payment: ' + $(if ($UseVnPay) { 'VNPAY Sandbox' } else { 'LOCAL SIMULATION (no real money)' }))
$env:Demo__EnableTripSimulation = if ($EnableTripSimulation -and -not $UseVnPay) { 'true' } else { 'false' }
if ($env:Demo__EnableTripSimulation -eq 'true') { Write-Host 'MRcar trip lifecycle simulation: ENABLED (demo database only)' }
$env:Demo__Seed = 'false'
$env:Account__SeedDemoAdmin = 'false'
$localPath = Join-Path (Join-Path $HOME '.car-rental') 'mrcar.local.json'
if (-not (Test-Path -LiteralPath $localPath)) {
    & (Join-Path $PSScriptRoot 'init-local-config.ps1')
}
$local = Get-Content -LiteralPath $localPath -Raw | ConvertFrom-Json
if (-not $local.Jwt.SigningKeyBase64 -or [Convert]::FromBase64String($local.Jwt.SigningKeyBase64).Length -lt 32) {
    throw 'Local JWT signing key is missing or invalid.'
}
$env:Jwt__SigningKeyBase64 = $local.Jwt.SigningKeyBase64
$mode = if ($UseSmtp) { 'Smtp' } else { [string]$local.Account.EmailMode }
if ($mode -notin @('Smtp','DevSink')) { throw 'EmailMode must be Smtp or DevSink.' }
$env:Account__EmailMode = $mode
$env:Account__EnableDevMailSink = if ($mode -eq 'DevSink') { 'true' } else { 'false' }
if ($mode -eq 'Smtp') {
    $env:Account__Smtp__Username = [string]$local.Account.Smtp.Username
    $env:Account__Smtp__AppPassword = ([string]$local.Account.Smtp.AppPassword).Replace(' ', '')
    if (-not $env:Account__Smtp__Username -or -not $env:Account__Smtp__AppPassword) { throw 'Fill Gmail Username and AppPassword in the local configuration.' }
} else {
    Remove-Item Env:Account__Smtp__Username,Env:Account__Smtp__AppPassword -ErrorAction SilentlyContinue
}
foreach ($name in @('TmnCode','HashSecret','PaymentUrl','ApiUrl','ReturnUrl')) {
    $value = [string]$local.VnPay.$name
    if ($name -eq 'ReturnUrl' -and -not $value) { $value = 'https://localhost:7043/api/v1/payments/vnpay/return' }
    if ($value) { [Environment]::SetEnvironmentVariable("VnPay__$name", $value, 'Process') }
    else { [Environment]::SetEnvironmentVariable("VnPay__$name", $null, 'Process') }
}
Write-Host "MRcar email delivery mode: $mode"
$env:Booking__EnableLifecycleWorker = 'true'
$env:Booking__EnableNotificationWorker = 'true'
$env:Vehicle__EnableDocumentWorker = 'true'
$env:Account__EnableExpiryWorker = 'true'
Push-Location (Join-Path $root 'backend')
try {
    & dotnet run --project src/CarRental.Api --launch-profile https
    if ($LASTEXITCODE -ne 0) { throw "Backend exited with code $LASTEXITCODE." }
} finally { Pop-Location }
