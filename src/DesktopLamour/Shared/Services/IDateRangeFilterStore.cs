// Copyright © 2026 DesktopLamour. All rights reserved.
namespace DesktopLamour.Shared.Services;

/// <summary>
/// 2026-12-26 — "nhớ ngày đã chọn" cho mọi màn có lọc Từ/Đến. Các ViewModel lọc đều là Transient (mở
/// lại màn = ViewModel mới = về ngày mặc định), nên lựa chọn được giữ ở store Singleton này, chỉ trong
/// bộ nhớ: tắt app là mất (theo yêu cầu "chỉ tới khi tắt app").
///
/// Quy ước dùng (xem từng ViewModel): chỉ ghi khi NGƯỜI DÙNG đổi Kỳ / Từ / Đến. Mở lại màn:
///   • Kỳ là preset ("Hôm nay", "Tuần này"...) → chọn lại preset đó, ngày tính theo HÔM NAY
///     (nên "Hôm nay" qua hôm sau tự lên ngày mới).
///   • Kỳ "Tùy chọn" (gõ/chọn ngày tay) → giữ đúng From/To đã chọn.
///   • Chưa từng đổi → không có gì trong store → ngày mặc định như cũ.
/// </summary>
public interface IDateRangeFilterStore
{
    DateRangeFilterState? Get(string key);
    void Set(string key, DateRangeFilterState state);
}

public sealed record DateRangeFilterState(string? Period, DateTime? From, DateTime? To);

/// <summary>Khoá cho từng màn — mỗi màn nhớ riêng.</summary>
public static class DateRangeFilterKeys
{
    public const string Accounting               = "Accounting.CashLedger";
    public const string BulkReceiptSearch        = "Accounting.BulkReceiptSearch";
    public const string CashLedgerReport         = "Accounting.CashLedgerReport";
    public const string DepositDeductionReport   = "Deposits.DeductionReport";
    public const string SalesOrderList           = "Sales.OrderList";
    public const string SalesOrderReport         = "Sales.OrderReport";
    public const string SalesReturnList          = "SalesReturn.List";
    public const string TongHopTonKho            = "Warehouse.TongHopTonKho";
    public const string WarehouseTransactionList = "Warehouse.TransactionList";
}
