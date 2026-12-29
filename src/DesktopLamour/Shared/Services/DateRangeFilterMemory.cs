// Copyright © 2026 DesktopLamour. All rights reserved.
namespace DesktopLamour.Shared.Services;

/// <summary>
/// Hàm tính khoảng ngày của 1 Kỳ tại ngày <c>today</c>; trả <c>null</c> cho Kỳ "Tùy chọn"/không biết.
/// Mỗi màn truyền hàm của mình (StandardDatePeriods.Range, CashLedgerReportPeriods.Range...).
/// </summary>
public delegate (DateTime From, DateTime To)? DatePeriodRange(string? period, DateTime today);

/// <summary>
/// 2026-12-26 — logic dùng chung của "nhớ ngày đã chọn" (xem <see cref="IDateRangeFilterStore"/>).
/// </summary>
public static class DateRangeFilterMemory
{
    /// <summary>
    /// Ghi lựa chọn hiện tại. Nếu Từ/Đến đúng bằng khoảng của Kỳ đang chọn (tính theo hôm nay) → nhớ Kỳ
    /// (mở lại tính theo ngày mới); ngược lại (đã chỉnh tay) → nhớ thành Kỳ tùy chọn với đúng ngày.
    /// </summary>
    public static void Remember(this IDateRangeFilterStore store, string key, string? period,
        DateTime? from, DateTime? to, DatePeriodRange range, string? customPeriod)
    {
        var matchesPreset = range(period, DateTime.Today) is { } r
                            && from?.Date == r.From && to?.Date == r.To;
        store.Set(key, new DateRangeFilterState(matchesPreset ? period : customPeriod, from?.Date, to?.Date));
    }

    /// <summary>
    /// Lựa chọn cần áp khi mở lại màn: Kỳ preset → khoảng ngày tính lại theo hôm nay; Kỳ tùy chọn →
    /// đúng ngày đã nhớ. <c>null</c> = chưa từng chọn → màn giữ mặc định của nó.
    /// </summary>
    public static DateRangeFilterState? Recall(this IDateRangeFilterStore store, string key, DatePeriodRange range)
    {
        if (store.Get(key) is not { } saved) return null;
        return range(saved.Period, DateTime.Today) is { } r
            ? saved with { From = r.From, To = r.To }
            : saved;
    }
}

/// <summary>
/// Bộ Kỳ chung của các màn danh sách/Quỹ (Hôm nay, Hôm qua, Tuần này, Tháng này...) — trước đây mỗi
/// ViewModel tự viết lại cùng 1 switch.
/// </summary>
public static class StandardDatePeriods
{
    public const string Custom = "Tùy chọn";

    public static (DateTime From, DateTime To)? Range(string? period, DateTime today)
    {
        today = today.Date;
        switch (period)
        {
            case "Hôm nay":     return (today, today);
            case "Hôm qua":     return (today.AddDays(-1), today.AddDays(-1));
            case "Tuần này":
                return (today.AddDays(-(int)today.DayOfWeek + (today.DayOfWeek == DayOfWeek.Sunday ? -6 : 1)), today);
            case "Tháng này":
            {
                var from = new DateTime(today.Year, today.Month, 1);
                return (from, from.AddMonths(1).AddDays(-1));
            }
            case "Tháng trước":
            {
                var from = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
                return (from, from.AddMonths(1).AddDays(-1));
            }
            case "Quý này":
            {
                var from = new DateTime(today.Year, ((today.Month - 1) / 3) * 3 + 1, 1);
                return (from, from.AddMonths(3).AddDays(-1));
            }
            case "Năm nay":     return (new DateTime(today.Year, 1, 1), new DateTime(today.Year, 12, 31));
            case "Đầu tháng đến hiện tại": return (new DateTime(today.Year, today.Month, 1), today);
            default:            return null;   // "Tùy chọn"
        }
    }
}
