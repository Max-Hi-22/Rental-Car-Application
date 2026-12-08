$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
function Invoke-Checked {
    param([string]$Exe, [string[]]$ArgumentList)
    & $Exe @ArgumentList
    if ($LASTEXITCODE -ne 0) { throw "$Exe failed (exit $LASTEXITCODE): $($ArgumentList -join ' ')" }
}
try {
    Push-Location backend
    try {
        Invoke-Checked dotnet @('add','src/CarRental.Api','package','System.Security.Cryptography.Pkcs','--version','10.0.13')
        foreach ($name in @('CarRental.UnitTests','CarRental.IntegrationTests')) {
            $dir = "tests/$name"
            $project = "$dir/$name.csproj"
            if (-not (Test-Path $project)) {
                Invoke-Checked dotnet @('new','xunit','--framework','net10.0','--name',$name,'--output',$dir,'--no-restore')
                if (Test-Path "$dir/UnitTest1.cs") { Remove-Item "$dir/UnitTest1.cs" }
            }
            Invoke-Checked dotnet @('sln','CarRental.sln','add',$project)
            Invoke-Checked dotnet @('add',$project,'reference','src/CarRental.Api/CarRental.Api.csproj')
        }
        Invoke-Checked dotnet @('add','tests/CarRental.IntegrationTests/CarRental.IntegrationTests.csproj','package','Microsoft.AspNetCore.Mvc.Testing','--version','10.0.12')
        Invoke-Checked dotnet @('test','CarRental.sln','--nologo')
        Invoke-Checked dotnet @('list','src/CarRental.Api/CarRental.Api.csproj','package','--vulnerable','--include-transitive')
    } finally { Pop-Location }
    Push-Location frontend
    try {
        Invoke-Checked npm.cmd @('install','--save-dev','--save-exact','vitest@5')
        Invoke-Checked npm.cmd @('pkg','set','scripts.test=vitest run')
        Invoke-Checked npm.cmd @('run','test')
        Invoke-Checked npm.cmd @('run','lint')
        Invoke-Checked npm.cmd @('run','build')
    } finally { Pop-Location }
    Write-Host 'Foundation checks completed. Review test results and vulnerability audit before committing.' -ForegroundColor Green
} finally { Pop-Location }
