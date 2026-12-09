# Car Rental Management Application

Local self-drive car rental management application. ASP.NET Core Web API (.NET 10), EF Core, SQL Server, React, TypeScript and Tailwind CSS. Modular monolith with six feature modules.

## Prerequisites

- .NET SDK 10.0.401 or compatible SDK allowed by `backend/global.json`.
- Node.js 24, npm, Git, SQL Server (Express or compatible local edition).
- Windows PowerShell / VS Code; SQL Server Management Studio is optional.

Check installed versions with `dotnet --info`, `node --version`, `npm.cmd --version`, and `git --version`.

## First run (Windows)

From the repository root, run:

```powershell
cd backend
dotnet restore CarRental.sln
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:CarRentalDb" "Server=localhost\SQLEXPRESS;Database=CarRentalDb;Trusted_Connection=True;TrustServerCertificate=True;" --project src/CarRental.Api
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
$rng.Dispose()
dotnet user-secrets set "Jwt:SigningKeyBase64" $jwtKey --project src/CarRental.Api
Remove-Variable jwtKey, bytes, rng
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef database update --project src/CarRental.Api --startup-project src/CarRental.Api
cd ..
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/setup-https.ps1
cd frontend
npm.cmd ci
cd ..
```

Adjust the SQL Server instance to your own machine. Each developer uses their own local database. Never commit credentials, exported certificates, or private keys. The certificate script trusts and exports the development certificate to `$HOME/.car-rental` (not the repo). Approve the trust dialog if prompted. Keep the private key local. `-ExecutionPolicy Bypass` applies only to the invoked PowerShell process.

## Run the application

Terminal 1 (repository root):

```powershell
cd backend
dotnet run --project src/CarRental.Api --launch-profile https
```

Terminal 2 (repository root):

```powershell
cd frontend
npm.cmd run dev
```

- Web: https://localhost:5173
- API: https://localhost:7043/api/v1/health
- Database check (Development): https://localhost:7043/api/v1/health/database
- OpenAPI (Development): https://localhost:7043/openapi/v1.json

Frontend calls relative `/api/v1/...` URLs through the Vite proxy. HTTPS is enabled on both local servers for future Secure cookies and bearer authentication. The proxy accepts the self-signed certificate only for its fixed local target; this is not production TLS configuration.

## Tests

From repository root:

```powershell
cd backend
dotnet test CarRental.sln
dotnet list src/CarRental.Api/CarRental.Api.csproj package --vulnerable --include-transitive
cd ../frontend
npm.cmd run test
npm.cmd run lint
npm.cmd run build
```

The initial xUnit tests cover shared wire enum values and the HTTP pipeline health endpoint. They do not prove SQL transaction, booking, payment, authorization or other business behavior. Vitest checks shared frontend utilities and constants. GitHub Actions runs the same compile/test checks without connecting to SQL Server. Real isolated SQL integration/concurrency tests are added as business modules are implemented; never use a personal or production database for destructive tests.

## Database workflow

The initial migration creates Identity and shared infrastructure tables and seeds the four roles. Run existing migrations with `dotnet ef database update`; do not generate another initial migration. Only the integration maintainer creates shared migrations after reviewed entity/config changes. Full demo data, actual sign-in, payment gateways and business services are not yet implemented. Do not use real identity documents or real payment credentials in development fixtures.

## Repository workflow

`main` is the stable release branch and `dev` is integration. Use a feature branch, commit working increments, and open reviewed pull requests to `dev`. Do not push directly to `main` or `dev`. Do not duplicate shared contracts, the API client or DbContext. Do not commit secrets or local database files.

## Foundation scope

Local scaffolding only; not a deployed service. The local HTTPS addresses above are not public callback URLs. OAuth and VNPAY require separate supported configuration and testing. No fake payment success may be presented as a real gateway result.
