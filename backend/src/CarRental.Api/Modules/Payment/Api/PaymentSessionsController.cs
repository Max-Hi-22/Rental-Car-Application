using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CarRental.Api.Shared.Contracts.Enums;
using System.Net;

namespace CarRental.Api.Modules.Payment.Api;

[ApiController]
[Authorize]
public sealed class PaymentSessionsController(PaymentSessionService sessions) : ControllerBase
{
    [HttpPost("api/v1/bookings/{bookingId:guid}/payments/advance/sessions")]
    public async Task<ActionResult<ApiResponse<PaymentSessionDto>>> CreateAdvanceSession(
        Guid bookingId, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();

        var remoteIp = HttpContext.Connection.RemoteIpAddress;

        var clientIp = remoteIp is null || IPAddress.IsLoopback(remoteIp)
            ? "127.0.0.1"
            : remoteIp.IsIPv4MappedToIPv6
                ? remoteIp.MapToIPv4().ToString()
                : remoteIp.ToString();
        var data = await sessions.CreateAdvanceSessionAsync(bookingId, accountId, clientIp, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, Wrap(data, "Tạo phiên thanh toán thành công."));
    }

    [HttpGet("api/v1/payment-sessions/{sessionId:guid}")]
    public async Task<ActionResult<ApiResponse<PaymentSessionDto>>> GetSession(
        Guid sessionId, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();

        var data = await sessions.GetSessionAsync(
            sessionId, accountId, User.IsInRole(RoleNames.Admin), cancellationToken);
        return Ok(Wrap(data, "Lấy phiên thanh toán thành công."));
    }

    [HttpPost("api/v1/bookings/{bookingId:guid}/payments/remaining/sessions")]
    public async Task<ActionResult<ApiResponse<PaymentSessionDto>>> CreateRemainingSession(
        Guid bookingId, [FromBody] CreateRemainingSessionRequest request,
        [FromServices] PaymentRemainingService remaining, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();

        var remoteIp = HttpContext.Connection.RemoteIpAddress;

        var clientIp = remoteIp is null || IPAddress.IsLoopback(remoteIp)
            ? "127.0.0.1"
            : remoteIp.IsIPv4MappedToIPv6
                ? remoteIp.MapToIPv4().ToString()
                : remoteIp.ToString();
        var data = await remaining.CreateRemainingSessionAsync(
            bookingId, accountId, request.PaymentMethod, clientIp, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, Wrap(data, "Tạo phiên thanh toán thành công."));
    }
    [HttpPost("api/v1/payment-sessions/{sessionId:guid}/simulate-confirm")]
    public async Task<ActionResult<ApiResponse<PaymentSessionDto>>> ConfirmSimulation(
        Guid sessionId, [FromServices] PaymentGatewayResultService results, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId)) return Unauthorized();
        await results.ConfirmLocalAsync(sessionId, accountId, cancellationToken);
        var data = await sessions.GetSessionAsync(sessionId, accountId, false, cancellationToken);
        return Ok(Wrap(data, "Đã ghi nhận giao dịch kiểm thử."));
    }

    private bool TryGetAccountId(out Guid accountId)
        => Guid.TryParse(User.FindFirst(AuthClaimNames.AccountId)?.Value, out accountId);

    private ApiResponse<PaymentSessionDto> Wrap(PaymentSessionDto data, string message)
        => new(true, message, data, Array.Empty<ApiError>(), HttpContext.TraceIdentifier);
}
public sealed record CreateRemainingSessionRequest(PaymentMethod PaymentMethod);