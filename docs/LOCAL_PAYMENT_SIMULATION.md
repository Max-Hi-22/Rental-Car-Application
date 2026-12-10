# Local online payment simulation (Development)

`run-demo-backend.ps1` enables the internal QR simulator by default. Use `-UseVnPay` to restore the existing VNPAY Sandbox integration. The simulator cannot be enabled outside ASP.NET Development. Do not use the local demo environment for real funds.

- New online sessions use a `LOCALQR-` merchant reference and `isSimulated: true`. The existing `VNPAY` method enum is retained for compatibility with existing schema; the UI labels simulated transactions separately. The QR encodes only `MRCAR-DEMO:<session-id>`, not a bank account or payment instruction.
- The renter opens `/payment/simulate?sessionId=...` and presses **Đã thanh toán**. The authenticated server derives the amount from the persisted session, validates ownership and current booking/payment eligibility, checks expiration under the payment lock, and records an explicitly simulated transaction. Real callback verification remains unchanged. No fake external callback is used.
- Advance (40%) continues through the durable `ADVANCE_VERIFIED` outbox and existing Booking application handler; remaining balance (60%) uses the existing Payment application/settlement flow. Refunds of simulated charges are simulated. The QR scan itself does not verify or move funds.
- Expired and canceled local sessions cannot be confirmed. Duplicate button presses reuse the existing result. A background worker closes expired local sessions. Real VNPAY sessions are never converted or marked unpaid by simulation; use a new booking for demonstration if previous VNPAY attempts remain pending or unresolved.
- No new schema migration or dependencies. Existing Gmail/JWT config remains required by the startup script.

## Manual acceptance checklist

1. Start demo backend, create a new booking, and have the owner accept. Pay advance: scan QR (text only), press confirmation, verify `isSimulated: true` and the booking becomes CONFIRMED after application.
2. Reload or submit the same session twice: only one transaction; another user cannot confirm the session. Wait for a session to expire or cancel the booking before confirming: rejected.
3. Complete a trip and pay the remaining amount online; verify FULLY_PAID and owner settlement. Cancel an eligible paid trip; verify correct simulated refund and fee.
4. Confirm original VNPAY session cannot use the simulator, even if enabled. With `-UseVnPay`, new sessions use VNPAY and the simulation confirmation endpoint is disabled. With non-Development environment, enabling the option has no effect.
5. Run backend tests and frontend build/lint/tests on the actual machine. Do not present the manual checklist as executed results until verified.
