// Copyright © 2026 DesktopLamour. All rights reserved.
namespace DesktopLamour.Features.HomePage.Sales.Domain.Models;

public static class SalesOrderReportPeriods
{
    public const string Today      = "Hôm nay";
    public const string Yesterday  = "Hôm qua";
    public const string ThisWeek   = "Tuần này";
    public const string LastWeek   = "Tuần trước";
    public const string ThisMonth  = "Tháng này";
    public const string LastMonth  = "Tháng trước";
    public const string MonthToDate = "Đầu tháng đến hiện tại";
    public const string ThisQuarter = "Quý này";
    public const string ThisYear    = "Năm nay";
    public const string Custom      = "Tùy chỉnh";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Today, Yesterday, ThisWeek, LastWeek,
        ThisMonth, LastMonth, MonthToDate, ThisQuarter, ThisYear,
        Custom,
    };

    // Khoảng ngày của 1 kỳ; null = "Tùy chỉnh" (giữ nguyên Từ/Đến đang nhập). Dùng chung cho việc chọn
    // kỳ → điền ngày (ApplyPeriodPreset) và sửa ngày → tự khớp lại kỳ (Match).
    public static (DateTime From, DateTime To)? Range(string period, DateTime today)
    {
        static DateTime StartOfWeek(DateTime d) => d.AddDays(-((7 + (d.DayOfWeek - DayOfWeek.Monday)) % 7)).Date;
        static DateTime EndOfMonth(DateTime d) => new(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month));

        switch (period)
        {
            case Today:       return (today, today);
            case Yesterday:   return (today.AddDays(-1), today.AddDays(-1));
            case ThisWeek:    return (StartOfWeek(today), today);
            case LastWeek:
                var lastWeekStart = StartOfWeek(today).AddDays(-7);
                return (lastWeekStart, lastWeekStart.AddDays(6));
            case ThisMonth:   return (new DateTime(today.Year, today.Month, 1), EndOfMonth(today));
            case LastMonth:
                var lastMonth = today.AddMonths(-1);
                return (new DateTime(lastMonth.Year, lastMonth.Month, 1), EndOfMonth(lastMonth));
            case MonthToDate: return (new DateTime(today.Year, today.Month, 1), today);
            case ThisQuarter: return (new DateTime(today.Year, ((today.Month - 1) / 3) * 3 + 1, 1), today);
            case ThisYear:    return (new DateTime(today.Year, 1, 1), today);
            default:          return null;
        }
    }

    // Kỳ có sẵn khớp đúng khoảng Từ–Đến, hoặc null nếu không kỳ nào khớp (→ "Tùy chỉnh").
    // Nhiều kỳ có thể trùng khoảng (vd. ngày mùng 1: "Hôm nay" = "Đầu tháng đến hiện tại") → lấy kỳ
    // đứng trước trong All; `preferred` (kỳ đang chọn) được ưu tiên để không tự đổi kỳ người dùng đã chọn.
    public static string? Match(DateTime from, DateTime to, DateTime today, string? preferred = null)
    {
        bool Is(string period) => Range(period, today) is { } r && r.From == from.Date && r.To == to.Date;

        if (preferred is not null && preferred != Custom && Is(preferred)) return preferred;
        return All.FirstOrDefault(p => p != Custom && Is(p));
    }
}
