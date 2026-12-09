using System.Text.Json;

namespace CarRental.Api.Modules.Booking.Application;

public static class BookingNotificationText
{
    public static (string Title, string Message) Describe(string eventType, string payload, bool owner)
    {
        if (eventType == "BOOKING_STATUS_CHANGED")
        {
            // Use the historical event, never the booking's current status (worker may run late).
            string? status = null;
            try
            {
                using var json = JsonDocument.Parse(payload);
                if (json.RootElement.ValueKind == JsonValueKind.Object &&
                    json.RootElement.TryGetProperty("newStatus", out var value) && value.ValueKind == JsonValueKind.String)
                    status = value.GetString();
            }
            catch (JsonException) { /* Old or malformed payload: keep a neutral notification. */ }
            return status?.ToUpperInvariant() switch
            {
                "PENDING" => owner ? ("Yêu cầu thuê mới", "Bạn có yêu cầu thuê xe mới. Hãy kiểm tra và phản hồi.") : ("Đã gửi yêu cầu thuê", "Yêu cầu đang chờ chủ xe phản hồi."),
                "ACCEPTED" => owner ? ("Đã chấp nhận yêu cầu", "Lịch xe đang được giữ trong thời hạn thanh toán.") : ("Chủ xe đã đồng ý", "Hãy hoàn tất khoản ứng trước trong thời hạn giữ xe."),
                "CONFIRMED" => ("Chuyến thuê đã xác nhận", "Khoản ứng trước đã được xác nhận. Xem chi tiết lịch nhận xe."),
                "REJECTED" => ("Yêu cầu thuê bị từ chối", "Yêu cầu thuê không được chấp nhận. Xem chi tiết để biết thêm."),
                "EXPIRED" => ("Yêu cầu thuê đã hết hạn", "Thời hạn phản hồi hoặc giữ xe đã kết thúc."),
                "CANCELLED" => ("Chuyến thuê đã hủy", "Xem trạng thái thanh toán và hoàn tiền trong chi tiết chuyến."),
                "IN_PROGRESS" => ("Chuyến thuê đang diễn ra", "Chuyến thuê đã chuyển sang trạng thái đang thực hiện."),
                "COMPLETED" => ("Chuyến thuê đã hoàn thành", "Xem chi tiết chuyến và các khoản thanh toán còn lại nếu có."),
                _ => ("Cập nhật chuyến thuê", "Trạng thái yêu cầu thuê đã thay đổi. Vui lòng kiểm tra.")
            };
        }
        return eventType switch
        {
            "BOOKING_EXCEPTION_CHANGED" => ("Cập nhật sự cố chuyến thuê", "Có cập nhật sự cố. Vui lòng kiểm tra chi tiết chuyến thuê."),
            "BOOKING_CANCELLED" => ("Chuyến thuê đã hủy", "Kiểm tra trạng thái thanh toán và hoàn tiền nếu có."),
            "TRIP_COMPLETED" => ("Hoàn thành chuyến thuê", "Xem chi tiết chuyến, đánh giá và thanh toán."),
            "BOOKING_SAFETY_BLOCK_RELEASED" => ("Cập nhật an toàn phương tiện", "Admin đã xác nhận phương tiện an toàn. Việc xử lý sự cố có thể vẫn tiếp tục."),
            "BOOKING_RESPONSE_REMINDER" => ("Sắp hết hạn phản hồi", "Yêu cầu thuê sắp hết hạn phản hồi."),
            "BOOKING_PAYMENT_REMINDER" => ("Nhắc thanh toán ứng trước", "Thời gian giữ xe sắp hết. Kiểm tra thanh toán."),
            "BOOKING_PICKUP_REMINDER" => ("Sắp đến giờ nhận xe", "Kiểm tra lịch và thông tin nhận xe."),
            "BOOKING_RETURN_REMINDER" => ("Sắp đến giờ trả xe", "Kiểm tra lịch trả xe."),
            "REVIEW_CREATED" => ("Xe của bạn có đánh giá mới", "Khách thuê đã gửi đánh giá. Mở chuyến thuê để xem và phản hồi."),
            "REVIEW_REPLY_CREATED" => ("Chủ xe đã phản hồi đánh giá", "Mở chuyến thuê để xem phản hồi của chủ xe."),
            _ => ("Cập nhật chuyến thuê", "Vui lòng kiểm tra chi tiết chuyến thuê.")
        };
    }
}
