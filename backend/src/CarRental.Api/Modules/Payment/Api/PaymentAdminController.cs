using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Payment.Api;

[ApiController]
[Authorize(Roles = RoleNames.Admin)]
public sealed class PaymentAdminController(PaymentAdminService admin) : ControllerBase
{
    [HttpGet("api/v1/admin/payment-transactions")]
    public async Task<ActionResult<ApiResponse<PagedDto<PaymentTransactionDto>>>> GetTransactions(
        [FromQuery] Guid? bookingId, [FromQuery] PaymentTransactionStatus? status,
        [FromQuery] PaymentMethod? method, [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var data = await admin.GetTransactionsAsync(
            bookingId, status, method, fromDate, toDate, page, pageSize, cancellationToken);
        return Ok(Wrap(data, "Lấy danh sách giao dịch thành công."));
    }

    [HttpGet("api/v1/admin/refunds")]
    public async Task<ActionResult<ApiResponse<PagedDto<RefundDto>>>> GetRefunds(
        [FromQuery] Guid? bookingId, [FromQuery] RefundStatus? status,
        [FromQuery] RefundMethod? method, [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var data = await admin.GetRefundsAsync(
            bookingId, status, method, fromDate, toDate, page, pageSize, cancellationToken);
        return Ok(Wrap(data, "Lấy danh sách hoàn tiền thành công."));
    }

    [HttpPost("api/v1/admin/bookings/{bookingId:guid}/reconcile-payment")]
    public async Task<ActionResult<ApiResponse<ReconciliationResultDto>>> ReconcileBooking(
        Guid bookingId, [FromQuery] PaymentKind? kind, CancellationToken cancellationToken)
    {
        var data = await admin.ReconcileBookingAsync(bookingId, kind, cancellationToken);
        return Ok(Wrap(data, "Đối soát thanh toán thành công."));
    }

    [HttpPost("api/v1/admin/refunds/{refundId:guid}/reconcile")]
    public async Task<ActionResult<ApiResponse<object>>> ReconcileRefund(
        Guid refundId, CancellationToken cancellationToken)
    {
        var status = await admin.ReconcileRefundAsync(refundId, cancellationToken);
        return Ok(Wrap<object>(new { refundId, status }, "Đối soát hoàn tiền thành công."));
    }

    [HttpPost("api/v1/admin/refunds/{refundId:guid}/retry")]
    public async Task<ActionResult<ApiResponse<object?>>> RetryRefund(
        Guid refundId, CancellationToken cancellationToken)
    {
        await admin.RetryRefundAsync(refundId, cancellationToken);
        return StatusCode(StatusCodes.Status202Accepted,
            Wrap<object?>(null, "Đã gửi lại yêu cầu hoàn tiền."));
    }

    private ApiResponse<T> Wrap<T>(T data, string message)
        => new(true, message, data, Array.Empty<ApiError>(), HttpContext.TraceIdentifier);
}