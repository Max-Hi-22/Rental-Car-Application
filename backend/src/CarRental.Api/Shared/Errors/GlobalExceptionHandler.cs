using Microsoft.AspNetCore.Diagnostics;

namespace CarRental.Api.Shared.Errors;

public static class GlobalExceptionHandler
{
    // 404 is a valid business response, not a misconfigured error endpoint.
    public static ExceptionHandlerOptions CreateOptions() => new()
    {
        AllowStatusCode404Response = true,
        ExceptionHandler = WriteAsync
    };

    public static async Task WriteAsync(HttpContext context)
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var business = exception as BusinessException;
        var status = business?.Status ?? StatusCodes.Status500InternalServerError;
        var code = business?.Code ?? ErrorCodes.UnexpectedError;
        var message = status switch
        {
            400 => "Dữ liệu không hợp lệ.",
            401 => "Vui lòng đăng nhập.",
            403 => "Tài khoản không có quyền thực hiện.",
            404 => "Không tìm thấy tài nguyên.",
            409 => "Không thể thực hiện yêu cầu ở trạng thái hiện tại.",
            503 => "Dịch vụ phụ thuộc chưa sẵn sàng. Vui lòng thử lại.",
            500 => "Lỗi máy chủ.",
            _ => "Không thể thực hiện yêu cầu."
        };
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, message, null,
            [new ApiError(code, null, message)], context.TraceIdentifier), context.RequestAborted);
    }
}
