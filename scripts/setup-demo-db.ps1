[CmdletBinding()]
param(
    [string]$Server = '.\SQLEXPRESS',
    [switch]$GenerateMigration
)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Server) -or $Server.Contains(';')) { throw 'Invalid SQL Server instance.' }
$root = Split-Path -Parent $PSScriptRoot
function Invoke-Checked {
    param([string[]]$CommandArgs)
    & dotnet @CommandArgs
    if ($LASTEXITCODE -ne 0) { throw "dotnet command failed (exit $LASTEXITCODE)." }
}
$env:ConnectionStrings__CarRentalDb = "Server=$Server;Database=CarRental_Demo;Trusted_Connection=True;TrustServerCertificate=True;"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:Account__SeedDemoAdmin = 'false'
$env:Demo__Seed = 'false'
Push-Location (Join-Path $root 'backend')
try {
    Invoke-Checked -CommandArgs @('tool','restore')
    Invoke-Checked -CommandArgs @('build','CarRental.sln')
    $project = 'src/CarRental.Api'
    $migrationDir = Join-Path $project 'Shared/Persistence/Migrations'
    if ($GenerateMigration) {
        if (Get-ChildItem $migrationDir -Filter '*.cs' | Where-Object { $_.Name -match 'Testing|SchemaFix' }) {
            throw 'Local test migrations found. Generate the shared migration in a clean worktree instead.'
        }
        if (Get-ChildItem $migrationDir -Filter '*_IntegratedSchema.cs') {
            throw 'IntegratedSchema already exists. Do not generate a duplicate migration.'
        }
        Invoke-Checked -CommandArgs @('ef','migrations','add','IntegratedSchema','--project',$project,'--startup-project',$project,'--output-dir','Shared/Persistence/Migrations')
        Write-Host 'Migration generated. Review Up/Down and snapshot; commit all 3 migration files before distributing.' -ForegroundColor Yellow
        return
    }
    # Do not let each teammate invent a different schema migration.
    Invoke-Checked -CommandArgs @('ef','migrations','has-pending-model-changes','--project',$project,'--startup-project',$project)
    Invoke-Checked -CommandArgs @('ef','database','update','--project',$project,'--startup-project',$project,'--connection',$env:ConnectionStrings__CarRentalDb)
    $env:Demo__Password = 'DemoCar@2026' # local test fixture only; never a real-account credential
    $env:Demo__Seed = 'true'
    Invoke-Checked -CommandArgs @('run','--no-launch-profile','--project',$project)
    Write-Host 'CarRental_Demo is ready. Run scripts/run-demo-backend.ps1 from the repo root.' -ForegroundColor Green
} finally {
    Remove-Item Env:Demo__Password -ErrorAction SilentlyContinue
    Remove-Item Env:Demo__Seed -ErrorAction SilentlyContinue
    Pop-Location
}
