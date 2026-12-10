# Local trip lifecycle simulation

This opt-in development tool supports the live walkthrough of FR-BOK-13/14, UC-BOK-06/07, FR-PAY-07 and reviews without waiting for the scheduled trip. It is not a new renter permission in the business use cases.

From the repository root:

```powershell
powershell.exe -ExecutionPolicy Bypass -File .\scripts\run-demo-backend.ps1 -EnableTripSimulation
```

The backend must be in Development, connected to `CarRental_Demo`, explicitly opted in and using local payment simulation. The renter must own the booking and have an applied simulated advance transaction. An ordinary VNPAY advance is not accepted. Do not use actual customer data or switch to real payment for these bookings. Without the flag the API rejects simulation and the buttons disappear. `-UseVnPay` also disables simulation.

1. Create a new booking, have the owner accept it, and pay the 40% using the local QR payment.
2. On the renter booking detail, click **Bắt đầu chuyến thuê (mô phỏng)**. Confirm the dialog and verify `IN_PROGRESS`.
3. Click **Hoàn thành chuyến thuê (mô phỏng)** and confirm. Verify `COMPLETED` and the outstanding balance is still unpaid.
4. Use the existing balance payment panel to pay the 60% via local QR or cash simulation, then review the trip. The owner can reply as usual.

The simulation shares the start and completion handlers used by scheduled jobs, keeps authorization, transaction locks, eligibility, occupancy, payment checks and exception checks, and records distinct history reason codes and audit entries. It does not directly update Payment or Review. Actual simulated event times use the current server time; the booked schedule, quote, original reservation and its scheduled end + 120-minute buffer are not changed. The ordinary worker still releases the buffer only when the real scheduled buffer expires. Simulated bookings are test fixtures: actual timestamps are intentionally earlier than scheduled ones and analytics for this database are not production evidence.

Verification checklist: both flags off and non-demo database reject; another renter/owner cannot operate the booking; pending/accepted/cancelled/blocked booking cannot be accelerated; no duplicate transition or completion event on repeated clicks; normal lifecycle still respects its deadlines; original reservation remains blocked; balance and review only open at completion; simulated QR/cash balance records exactly once. Run the relevant .NET and frontend tests and verify against the local SQL Server before using in a demo.
