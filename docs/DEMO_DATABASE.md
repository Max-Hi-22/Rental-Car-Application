# Shared development database — CarRental_Demo

## Scope
Each member runs a local SQL Server instance and gets the same fixture design, not a shared live database. IDs of base accounts/listings are stable; booking dates are relative to initial seed time, payment/file IDs are generated, and encrypted fields/password hashes are machine-specific. No personal data, actual license/ID scans, photos of real rental vehicles, credentials to real services, MDF/BAK or runtime files should be committed. The optional catalogue upgrade caches licensed model-reference photographs outside the repository. The stock images are labelled synthetic test illustrations. All historical payment references start with DEMO- and are synthetic, marked `IsSimulated`; they are for local read/UI/remaining-cash/obligation checks, NOT for submitting refund or reconciliation calls to VNPAY. Use a new sandbox booking to test a real gateway callback/refund.

## Coordinator: one canonical schema migration
On a clean worktree of the integrated branch, with .NET 10 and SQL Server installed, run from repository root:

```powershell
.\scripts\setup-demo-db.ps1 -GenerateMigration
```

This creates `IntegratedSchema` and its Designer plus updated `AppDbContextModelSnapshot.cs` using the actual EF model. Review Up/Down, constraints, seed roles and table list. Do not include older local `*Testing` or `*SchemaFix` migrations. If schema changes later, generate one new migration after merging the model changes. Do not edit the already-applied migration.

```powershell
.\scripts\setup-demo-db.ps1
```

If that works, stage the actual generated migration files, designer and snapshot with the seed source, then commit/push the integration branch. Do not commit `backend/data`, `.car-rental`, user secrets or SQL backups. Only the coordinator generates shared migrations.

## Every member: setup once (or after new migrations)
Pull the integration branch containing both the seed code and canonical migration, stop any running instance of the app, and run:

```powershell
.\scripts\setup-demo-db.ps1 -Server '.\SQLEXPRESS'
```

For a different SQL Server instance, substitute its local name e.g. `localhost` (Windows integrated authentication; the script never creates SQL logins). If PowerShell blocks a trusted local script, invoke `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-demo-db.ps1` for that process only. Do not use a global execution policy change.

The script builds, verifies no pending EF model changes, applies migrations, and executes the one-shot seed before web workers start. The seed only accepts `Development` and `CarRental_Demo`. It refuses a populated database without its own marker. Reruns restore missing seed image files in the current worktree when the stored hash matches; run setup in the worktree used to launch the app. Existing demo data is not overwritten or reset on reruns; pending/accepted bookings expire according to real policy. Do not run multiple seed processes concurrently. A failure can leave orphaned demo-only files; do not delete shared file directories or `.car-rental` keys. On rerun after a partial live scenario, the idempotency record/marker is used to resume; if a partial run is older than idempotency retention use a fresh dedicated demo database after inspecting/backup, not an automatic delete.

## Run
Backend terminal, repository root:

```powershell
.\scripts\run-demo-backend.ps1
```

This defaults to DevSink for test accounts; to test real email with an actual recipient configure SMTP environment variables in the terminal and pass `-UseSmtp`. Do not send mail to the `.test` demo addresses. VNPAY configuration is separate. JWT key is created for the current terminal if missing; restart with the same key to keep sessions valid. See existing `scripts/setup-https.ps1` for local certificates if necessary.

Frontend terminal:

```powershell
cd frontend
npm.cmd ci
npm.cmd run dev
```

Open https://localhost:5173. Backend https://localhost:7043. Do not start a second web process on the same ports.

## Demo accounts
All emails below end with `@carrental.test`; all use the **local-only** fixture password `DemoCar@2026` on initial seed.

| Email prefix | State / permissions |
|---|---|
| admin | Administrator only |
| owner01 | Verified Renter + Vehicle Owner, vehicles 01–05 |
| owner02 | Verified Renter + Vehicle Owner, vehicles 06–10 |
| renter01 | Verified Renter |
| renter02 | Verified Renter |
| applicant | Verified Renter, pending owner application |
| guest | Email unverified, can sign in as Guest |
| pending | Email verified, CCCD/GPLX pending review |
| locked | Locked, login must be rejected |

## Catalogue and booking scenarios
All ten listings are APPROVED/ACTIVE, have three valid PNG files (one primary), registration/inspection/insurance fixtures and valid dates. Location code `79` is used as a test filter. Dates are relative to initial seed.

| No. | Car | Owner | VND/day |
|---|---|---|---:|
| 01 | Toyota Vios | owner01 | 650000 |
| 02 | Honda City | owner01 | 720000 |
| 03 | Hyundai Accent | owner01 | 580000 |
| 04 | Kia Morning | owner01 | 500000 |
| 05 | Mazda CX-5 | owner01 | 1100000 |
| 06 | Mitsubishi Xpander | owner02 | 850000 |
| 07 | Toyota Innova | owner02 | 900000 |
| 08 | Ford Ranger | owner02 | 1200000 |
| 09 | VinFast VF 5 | owner02 | 690000 |
| 10 | Hyundai Grand i10 | owner02 | 480000 |

- `DEMO50`: platform 50,000 VND; `OWNER100`: owner01 100,000; `OWNER80`: owner02 80,000; `EXPIRED50`: expired negative test. Live accepted booking uses DEMO50.
- Kia Morning: PENDING from renter01; Toyota Innova: ACCEPTED from renter02 (hold expires after one hour); Ford Ranger: REJECTED from renter01. Created via actual Booking/Payment services, not by direct status update. Grand i10 has a future owner-defined unavailable interval.
- Toyota Vios and Mitsubishi Xpander: COMPLETED/FULLY_PAID synthetic historical bookings, settled owner and reviews (5 and 4 stars).
- Honda City: COMPLETED/ADVANCE_PAID historical fixture with overdue 60% balance; use cash simulation to pay remaining amount. Never use its synthetic advance reference for a gateway refund.
- Other vehicles have no booking history; use them for fresh booking and cancellation tests.

## Verification checklist
1. Schema migrations complete; setup command exits zero. Search vehicles returns 10 seeded vehicles (before user changes). Open their images and details.
2. Sign in with admin, verified renter and each owner. Check `guest` can sign in and cannot book, `locked` cannot sign in. Pending docs and owner request appear in admin queue.
3. Check booking lists and 40/60 amounts, historic review, settlement and overdue balance. Accept a fresh PENDING request; accepted fixtures may expire while testing. Confirm vehicle 10 unavailable for its blocked interval.
4. Use new bookings with VNPAY Sandbox and configured provider credentials for callback, reconciliation, refund testing. Do not initiate gateway calls for synthetic payment references.
5. Verify P0 obligations: completed fully paid vehicle has no open obligations, overdue balance is blocked; pending or accepted booking is blocked. Use a new unused listing if testing delete without affecting seeded cases.
6. Statistics and Payment UI were absent/incomplete on the audited integration baseline; seeded data is available to their developers, but the seed does not implement those missing screens.

No automatic database drop/reset. If a clean rerun is required, first stop the app and confirm the dedicated local demo database is disposable, then manually remove only that database in SSMS and rerun setup. Existing identity/vehicle fixture files may remain unreferenced; runtime directories also contain files for other local databases so do not delete the entire directory.


## Optional catalogue upgrade — 20 vehicles with licensed reference photographs

Stop the backend and create a local backup of `CarRental_Demo` before the upgrade. Run from the repository root using Windows PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-demo-catalogue.ps1 -Server '.\SQLEXPRESS'
```

The script downloads three distinct reference photographs per model from the exact Wikimedia Commons titles in `scripts/demo-catalogue-photos.json`. It checks the advertised Creative Commons BY/BY-SA or public-domain license and attribution, converts the images into small PNG files and saves them with individual source/author/license metadata under `%USERPROFILE%\.car-rental\demo-catalogue-v2`. Keep this directory for future seed/file restoration. Use `-PhotosOnly` to download and inspect without touching SQL Server. The first run needs Internet; subsequent runs reuse validated cache files, and image serving does not require Internet. If a download or license check fails, the upgrade does not run. These are reference photos of vehicle models, potentially different years/trims/colors, not photographs of the actual fictitious rental vehicles. Credits are also included in the affected vehicle descriptions; the photos retain their respective licenses. Do not commit the cache, personal images, runtime files or database backups.

The original ten vehicle IDs, owners, locations, bookings, payments, reviews, promotions and availability data are preserved. Only untouched seed photo associations and their original fixture descriptions are replaced. Existing non-fixture or modified photo sets are skipped. Ten new listings are created with stable IDs, the same synthetic document fixtures, three public image files each and the existing demo owner accounts. A separate audit marker prevents repeated insertion or overwriting after the first successful upgrade. No schema change or new migration is needed. Normal setup without the upgrade option still creates the original ten fixtures on a new database. The upgraded seed uses the application's legacy locality codes; do not interpret them as a current administrative-address registry.

| No. | Additional car | Locality | Owner | VND/day |
|---|---|---|---|---:|
| 11 | Mercedes-Benz G-Class | Hanoi | owner01 | 4500000 |
| 12 | VinFast VF 8 | Da Nang | owner02 | 1200000 |
| 13 | Kia Carnival | Hanoi | owner01 | 1600000 |
| 14 | Hyundai Santa Fe | Dong Nai | owner02 | 1200000 |
| 15 | Toyota Fortuner | Khanh Hoa | owner01 | 1100000 |
| 16 | Toyota Corolla Cross | Lam Dong | owner02 | 850000 |
| 17 | Ford Everest | Can Tho | owner01 | 1350000 |
| 18 | Suzuki XL7 | Tay Ninh | owner02 | 700000 |
| 19 | Toyota Camry | Hai Phong | owner01 | 1100000 |
| 20 | Honda CR-V | Quang Ninh | owner02 | 1050000 |

Verify twenty fixture IDs (plus any user-created rows, less any deleted/hidden fixtures), ten locality codes among the untouched fixtures, image loading and filtering. Re-running the same command must not insert duplicates. Do not delete the database or the shared runtime files to retry. The catalogue is local educational test data only, never a production rental catalogue.
