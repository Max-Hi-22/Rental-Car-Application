[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$dir = Join-Path $HOME '.car-rental'
$path = Join-Path $dir 'mrcar.local.json'
if (-not (Test-Path -LiteralPath $path)) {
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $config = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'mrcar.local.example.json') -Raw | ConvertFrom-Json
    $key = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($key) } finally { $rng.Dispose() }
    $config.Jwt.SigningKeyBase64 = [Convert]::ToBase64String($key)
    $config | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $path -Encoding UTF8
}
Write-Host "Local configuration: $path (outside Git; never share its contents)."
