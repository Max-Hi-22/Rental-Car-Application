using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using CarRental.Api.Modules.Statistics.Infrastructure.Overview;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;

namespace CarRental.UnitTests;

public sealed class BookingStatisticsTests
{
    private static readonly DateOnly Day = new(2026, 12, 10);
    private static readonly DateTimeOffset Start = BookingStatisticsAggregation.Midnight(Day);
    private static BookingStatisticRow Row(BookingStatus status, DateTimeOffset created, int history = 5) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "{\"brand\":\"Toyota\",\"model\":\"Vios\"}", created, status, 1000, 900, 5, history);
    private static StatisticsFilterDto Filter(DateOnly end, StatisticsGroupBy group = StatisticsGroupBy.Day) => new(Day, end, group, null, null);
    [Fact]
    public void CountsCohortAndHistoricalEventsSeparately()
    {
        var a = Row(BookingStatus.Cancelled, Start);
        var b = Row(BookingStatus.Completed, Start.AddDays(-1));
        var c = Row(BookingStatus.Pending, Start.AddDays(1));
        var data = new BookingStatisticsData([a,b,c], [new(a.Id, BookingStatus.Confirmed, Start), new(a.Id, BookingStatus.Completed, Start.AddHours(1)), new(a.Id, BookingStatus.Cancelled, Start.AddHours(2)), new(b.Id, BookingStatus.Completed, Start.AddHours(3)), new(b.Id, BookingStatus.Completed, Start.AddHours(4))], [new(a.Id, CancellationReasonCode.RenterNoShow, Start.AddHours(2))]);
        var m = BookingStatisticsAggregation.Metrics(data, Start, Start.AddDays(1));
        Assert.Equal(1, m.BookingRequestCount); Assert.Equal(1, m.ConfirmedBookingCount); Assert.Equal(1, m.CompletedBookingCount);
        Assert.Equal(1, m.CancelledBookingCount); Assert.Equal(1, m.NoShowCount); Assert.Equal(100m, m.RequestCancellationRate);
        Assert.Equal(1000L, m.GrossBookingValue); Assert.Equal(900L, m.NetBookingValue);
        Assert.Equal(1, m.BookingStatusCounts!.Values.Sum()); Assert.Equal(1, m.BookingCancellationReasonCounts!["RENTER_NO_SHOW"]);
    }
    [Fact]
    public void EmptyPeriodsAreZeroAndUndefinedRatioIsNull()
    {
        var r = BookingStatisticsAggregation.Report(Filter(Day.AddDays(2)), new([],[],[]), Start.AddDays(4));
        Assert.Equal(3, r.Series.Count); Assert.All(r.Series, s => Assert.Equal(0, s.Metrics.BookingRequestCount));
        Assert.Null(r.Metrics.RequestCancellationRate); Assert.Empty(r.Rows); Assert.Equal(8, r.Metrics.BookingStatusCounts!.Count);
    }
    [Theory]
    [InlineData(StatisticsGroupBy.Month, 2)]
    [InlineData(StatisticsGroupBy.Year, 2)]
    public void CalendarBucketsUseVietnamBoundaries(StatisticsGroupBy group, int count)
    {
        var filter = Filter(new DateOnly(2027, 1, 5), group);
        var r = BookingStatisticsAggregation.Report(filter, new([],[],[]), Start.AddDays(40));
        Assert.Equal(count, r.Series.Count); Assert.Equal(Start, r.Series[0].PeriodStart); Assert.Equal(TimeSpan.FromHours(7), r.Series[0].PeriodStart.Offset);
        Assert.Equal(new DateTimeOffset(2026,12,31,17,0,0,TimeSpan.Zero), r.Series[0].PeriodEnd);
        Assert.Equal(r.Series[0].PeriodEnd, r.Series[1].PeriodStart);
    }
    [Fact]
    public void ReportsMissingHistoryAndUsesHistoricalVehicleLabel()
    {
        var a = Row(BookingStatus.Completed, Start, 1);
        var r = BookingStatisticsAggregation.Report(Filter(Day), new([a],[],[]), Start.AddDays(1));
        Assert.Equal(StatisticsDataQuality.InsufficientHistory, r.DataQuality); Assert.Equal("Toyota Vios", Assert.Single(r.Rows).Label);
        Assert.Equal(0, r.Metrics.CompletedBookingCount); // do not invent a missing event
    }
    [Fact]
    public void ValidatesScopeAndMaximumInclusiveDays()
    {
        var id = Guid.NewGuid(); var scope = new StatisticsScopeDto(id, false, id);
        BookingStatisticsAggregation.Validate(Filter(Day.AddDays(365)), scope);
        Assert.Throws<BusinessException>(() => BookingStatisticsAggregation.Validate(Filter(Day.AddDays(366)), scope));
        Assert.Throws<BusinessException>(() => BookingStatisticsAggregation.Validate(Filter(Day) with { OwnerId = Guid.NewGuid() }, scope));
        Assert.Throws<BusinessException>(() => BookingStatisticsAggregation.Validate(Filter(Day), scope with { OwnerId = Guid.NewGuid() }));
        Assert.Throws<BusinessException>(() => BookingStatisticsAggregation.Validate(Filter(Day) with { GroupBy = (StatisticsGroupBy)99 }, scope));
    }
    [Fact]
    public void ExportHasBomAndPreventsFormulaInjection()
    {
        var a = Row(BookingStatus.Pending, Start) with { Snapshot = "{\"brand\":\"=1+1\"}" };
        var report = BookingStatisticsAggregation.Report(Filter(Day), new([a],[],[]), Start.AddDays(1));
        var csv = BookingStatisticsExport.Csv(report);
        Assert.Equal(new byte[] { 0xef,0xbb,0xbf }, csv.Take(3).ToArray());
        Assert.Contains("'=1+1", Encoding.UTF8.GetString(csv));
        using var zip = new ZipArchive(new MemoryStream(BookingStatisticsExport.Xlsx(report)), ZipArchiveMode.Read);
        Assert.NotNull(zip.GetEntry("xl/workbook.xml"));
        using var stream = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = XDocument.Load(stream); XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        Assert.Empty(xml.Descendants(ns + "f")); Assert.Contains(xml.Descendants(ns + "t"), n => n.Value.StartsWith("=1+1"));
    }
}
