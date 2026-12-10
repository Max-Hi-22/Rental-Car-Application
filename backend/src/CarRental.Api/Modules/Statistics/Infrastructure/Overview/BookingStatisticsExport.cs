using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

// Same report and filter as the UI; no stored files or spreadsheet dependency.
public static class BookingStatisticsExport
{
    private static readonly string[] Headers = ["Loại dòng", "Nhãn", "Từ (VN)", "Đến trước (VN)", "Yêu cầu", "Xác nhận", "Hoàn thành", "Hủy (sự kiện)", "Từ chối", "Hết hạn", "No-show", "Tỷ lệ hủy (%)", "Giá trị gốc (VND)", "Giá trị sau giảm (VND)", .. Enum.GetValues<BookingStatus>().Select(WireEnum<BookingStatus>.Format), .. Enum.GetValues<CancellationReasonCode>().Select(c => "Hủy: " + WireEnum<CancellationReasonCode>.Format(c))];
    public static IReadOnlyList<object?[]> Rows(StatisticsReportDto r)
    {
        var list = new List<object?[]> { new object?[] {"MRcar - Booking", "Giá trị yêu cầu, không phải doanh thu"}, new object?[] {"Múi giờ", r.Timezone}, new object?[] {"Tạo lúc (VN)", r.GeneratedAt.ToOffset(TimeSpan.FromHours(7)).ToString("O")}, new object?[] {"Dữ liệu", WireEnum<StatisticsDataQuality>.Format(r.DataQuality)}, new object?[] {"Phiên bản", r.MetricDefinitionsVersion}, new object?[] {"Owner ID", r.Filter.OwnerId?.ToString() ?? "Theo quyền truy cập"}, new object?[] {"Vehicle ID", r.Filter.VehicleId?.ToString() ?? "Tất cả"}, new object?[] {"Nhóm", WireEnum<StatisticsGroupBy>.Format(r.Filter.GroupBy)}, Headers.Cast<object?>().ToArray() };
        var start = BookingStatisticsAggregation.Midnight(r.Filter.FromDate); var end = BookingStatisticsAggregation.Midnight(r.Filter.ToDate.AddDays(1));
        list.Add(Line("Tổng", "Toàn kỳ", start, end, r.Metrics));
        list.AddRange(r.Series.Select(s => Line("Thời gian", s.PeriodStart.ToString("yyyy-MM-dd"), s.PeriodStart, s.PeriodEnd, s.Metrics)));
        list.AddRange(r.Rows.Select(row => Line("Xe", row.Label + " · " + row.EntityId, start, end, row.Metrics)));
        return list;
    }
    private static object?[] Line(string kind, string label, DateTimeOffset start, DateTimeOffset end, StatisticsMetricsDto m) =>
        [kind, label, start.ToString("O"), end.ToString("O"), m.BookingRequestCount, m.ConfirmedBookingCount, m.CompletedBookingCount, m.CancelledBookingCount, m.RejectedBookingCount, m.ExpiredBookingCount, m.NoShowCount, m.RequestCancellationRate, m.GrossBookingValue, m.NetBookingValue,
         .. Enum.GetValues<BookingStatus>().Select(s => (object?)(m.BookingStatusCounts?.GetValueOrDefault(WireEnum<BookingStatus>.Format(s)) ?? 0)),
         .. Enum.GetValues<CancellationReasonCode>().Select(c => (object?)(m.BookingCancellationReasonCounts?.GetValueOrDefault(WireEnum<CancellationReasonCode>.Format(c)) ?? 0))];
    public static string CsvCell(object? value)
    {
        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        if (value is string && (text.TrimStart().StartsWith('=') || text.TrimStart().StartsWith('+') || text.TrimStart().StartsWith('-') || text.TrimStart().StartsWith('@') || text.StartsWith('\t') || text.StartsWith('\r') || text.StartsWith('\n'))) text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
    public static byte[] Csv(StatisticsReportDto r) => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Join("\r\n", Rows(r).Select(row => string.Join(",", row.Select(CsvCell)))) + "\r\n")).ToArray();
    public static byte[] Xlsx(StatisticsReportDto r)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            void Write(string path, string text) { using var stream = zip.CreateEntry(path).Open(); using var writer = new StreamWriter(stream, new UTF8Encoding(false)); writer.Write(text); }
            Write("[Content_Types].xml", """<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>""");
            Write("_rels/.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
            Write("xl/workbook.xml", """<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Booking" sheetId="1" r:id="rId1"/></sheets></workbook>""");
            Write("xl/_rels/workbook.xml.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>""");
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            string Clean(string text) => string.Concat(text.Where(ch => !char.IsControl(ch) || ch is '\t' or '\n' or '\r'));
            XElement Cell(object? value)
            {
                var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                if (value is int or long or decimal) return new XElement(ns + "c", new XElement(ns + "v", text));
                return new XElement(ns + "c", new XAttribute("t", "inlineStr"),
                    new XElement(ns + "is", new XElement(ns + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), Clean(text))));
            }
            var sheet = new XElement(ns + "worksheet", new XElement(ns + "sheetData",
                Rows(r).Select((row, i) => new XElement(ns + "row", new XAttribute("r", i + 1), row.Select(Cell)))));
            Write("xl/worksheets/sheet1.xml", sheet.ToString(SaveOptions.DisableFormatting));
        }
        return buffer.ToArray();
    }
}
