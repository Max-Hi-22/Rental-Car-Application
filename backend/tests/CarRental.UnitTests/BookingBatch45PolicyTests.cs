using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Promotion.Application.Redemption;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;
namespace CarRental.UnitTests;
public sealed class BookingBatch45PolicyTests
{
 [Theory][InlineData(BookingStatus.Completed,false,true)][InlineData(BookingStatus.Completed,true,false)][InlineData(BookingStatus.Cancelled,false,false)][InlineData(BookingStatus.InProgress,false,false)]
 public void ReviewEligibility(BookingStatus state,bool block,bool expected)=>Assert.Equal(expected,ReviewPolicy.Eligible(state,block));
 [Theory][InlineData(0)][InlineData(6)] public void RatingRejectsInvalid(int rating)=>Assert.Throws<BookingRequestException>(()=>ReviewPolicy.Rating(rating));
 [Theory][InlineData(" abc-1 ","ABC-1")][InlineData("abc",null)][InlineData("A B C",null)][InlineData("ＡBCD",null)] public void NormalizeCode(string code,string? expected)=>Assert.Equal(expected,RedemptionPolicy.Normalize(code));
 [Theory][InlineData(1,0,2,1,true)][InlineData(2,0,2,1,false)][InlineData(1,1,2,1,false)] public void Quota(int used,int own,int max,int limit,bool expected)=>Assert.Equal(expected,RedemptionPolicy.WithinQuota(used,own,max,limit));
 [Theory][InlineData(RedemptionStatus.Reserved,PromotionReleaseReason.BookingExpired,true)][InlineData(RedemptionStatus.Consumed,PromotionReleaseReason.OwnerFault,true)][InlineData(RedemptionStatus.Consumed,PromotionReleaseReason.NoFault,true)][InlineData(RedemptionStatus.Consumed,PromotionReleaseReason.PreConfirmCancelled,false)][InlineData(RedemptionStatus.Released,PromotionReleaseReason.NoFault,false)] public void ReleasePolicy(RedemptionStatus state,PromotionReleaseReason reason,bool expected)=>Assert.Equal(expected,RedemptionPolicy.CanRelease(state,reason));
 [Theory][InlineData(24,true)][InlineData(25,false)] public void CompletedReportWindow(int hours,bool expected){var now=DateTimeOffset.Parse("2026-12-08T00:00:00Z");Assert.Equal(expected,ExceptionPolicy.CanReport(BookingStatus.Completed,now.AddHours(-hours),now));}
 [Fact] public void NoShowOwnerOnlyAfterStart(){var now=DateTimeOffset.UtcNow;Assert.False(ExceptionPolicy.ActorCanReport(ExceptionType.RenterNoShow,false,now,now));Assert.False(ExceptionPolicy.ActorCanReport(ExceptionType.RenterNoShow,true,now,now.AddMinutes(1)));Assert.True(ExceptionPolicy.ActorCanReport(ExceptionType.RenterNoShow,true,now,now));}
 [Fact] public void RequireReason()=>Assert.Throws<BookingRequestException>(()=>ExceptionPolicy.Reason("short"));
}
