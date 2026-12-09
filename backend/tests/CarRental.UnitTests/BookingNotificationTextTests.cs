using CarRental.Api.Modules.Booking.Application;

namespace CarRental.UnitTests;

public class BookingNotificationTextTests
{
    [Theory]
    [InlineData("PENDING", true, "Yêu cầu thuê mới")]
    [InlineData("PENDING", false, "Đã gửi yêu cầu thuê")]
    [InlineData("ACCEPTED", true, "Đã chấp nhận yêu cầu")]
    [InlineData("ACCEPTED", false, "Chủ xe đã đồng ý")]
    [InlineData("CONFIRMED", false, "Chuyến thuê đã xác nhận")]
    [InlineData("REJECTED", false, "Yêu cầu thuê bị từ chối")]
    [InlineData("EXPIRED", false, "Yêu cầu thuê đã hết hạn")]
    [InlineData("IN_PROGRESS", false, "Chuyến thuê đang diễn ra")]
    [InlineData("COMPLETED", false, "Chuyến thuê đã hoàn thành")]
    public void StatusNotificationUsesHistoricalPayload(string status, bool owner, string expected)
        => Assert.Equal(expected, BookingNotificationText.Describe("BOOKING_STATUS_CHANGED", $$"""{"newStatus":"{{status}}"}""", owner).Title);

    [Theory]
    [InlineData("{}")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"newStatus\":3}")]
    public void InvalidPayloadUsesNeutralText(string payload)
        => Assert.Equal("Cập nhật chuyến thuê", BookingNotificationText.Describe("BOOKING_STATUS_CHANGED", payload, false).Title);

    [Theory]
    [InlineData("REVIEW_CREATED", "Xe của bạn có đánh giá mới")]
    [InlineData("REVIEW_REPLY_CREATED", "Chủ xe đã phản hồi đánh giá")]
    [InlineData("BOOKING_PAYMENT_REMINDER", "Nhắc thanh toán ứng trước")]
    public void EventHasSpecificTitle(string type, string title)
        => Assert.Equal(title, BookingNotificationText.Describe(type, "{}", false).Title);
}
