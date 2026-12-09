using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Payment.Api;

[ApiController]
[Authorize]
public sealed class PaymentQueryController(PaymentQueryService queries) : ControllerBase
{
    [HttpGet("api/v1/bookings/{bookingId:guid}/payment-summary")]
    public async Task<ActionResult<ApiResponse<PaymentSummaryDto>>> GetSummary(
        Guid bookingId, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();

        var data = await queries.GetSummaryAsync(
            bookingId, accountId, User.IsInRole(RoleNames.Admin), cancellationToken);
        return Ok(Wrap(data, "Lấy tổng hợp thanh toán thành công."));
    }

    [HttpGet("api/v1/bookings/{bookingId:guid}/transactions")]
    public async Task<ActionResult<ApiResponse<PagedDto<PaymentTransactionDto>>>> GetTransactions(
        Guid bookingId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();

        var data = await queries.GetTransactionsAsync(
            bookingId, accountId, User.IsInRole(RoleNames.Admin), page, pageSize, cancellationToken);
        return Ok(Wrap(data, "Lấy lịch sử giao dịch thành công."));
    }

    [HttpGet("api/v1/bookings/{bookingId:guid}/refunds")]
    public async Task<ActionResult<ApiResponse<PagedDto<RefundDto>>>> GetRefunds(
        Guid bookingId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();

        var data = await queries.GetRefundsAsync(
            bookingId, accountId, User.IsInRole(RoleNames.Admin), page, pageSize, cancellationToken);
        return Ok(Wrap(data, "Lấy lịch sử hoàn tiền thành công."));
    }

    [HttpGet("api/v1/payments/my-transactions")]
    public async Task<ActionResult<ApiResponse<PagedDto<PaymentTransactionDto>>>> GetMyTransactions(
        [FromQuery] PaymentTransactionStatus? status, [FromQuery] PaymentMethod? method,
        [FromQuery] DateTimeOffset? fromDate, [FromQuery] DateTimeOffset? toDate,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();

        var data = await queries.GetMyTransactionsAsync(
            accountId, status, method, fromDate, toDate, page, pageSize, cancellationToken);
        return Ok(Wrap(data, "Lấy lịch sử giao dịch cá nhân thành công."));
    }

    [Authorize(Roles = RoleNames.VehicleOwner)]
    [HttpGet("api/v1/owner/settlements")]
    public async Task<ActionResult<ApiResponse<PagedDto<OwnerSettlementDto>>>> GetOwnerSettlements(
        [FromQuery] SettlementStatus? status, [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();

        var data = await queries.GetOwnerSettlementsAsync(
            accountId, status, fromDate, toDate, page, pageSize, cancellationToken);
        return Ok(Wrap(data, "Lấy quyết toán thành công."));
    }

    private bool TryGetAccountId(out Guid accountId)
        => Guid.TryParse(User.FindFirst(AuthClaimNames.AccountId)?.Value, out accountId);

    private ApiResponse<T> Wrap<T>(T data, string message)
        => new(true, message, data, Array.Empty<ApiError>(), HttpContext.TraceIdentifier);
}