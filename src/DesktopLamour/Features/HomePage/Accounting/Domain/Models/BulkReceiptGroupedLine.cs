// Copyright © 2026 DesktopLamour. All rights reserved.
using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopLamour.Features.HomePage.Accounting.Domain.Models;

// 2026-09-26: 1 dòng trên tab "1. Hạch toán" của popup "Phiếu thu tiền mặt khách hàng hàng loạt" —
// GỘP các BulkReceiptLineItem có cùng CustomerId thành 1 dòng, Số tiền = tổng (khớp ảnh mẫu MISA:
// 1 khách hàng có nhiều hóa đơn được chọn cùng lúc chỉ hiện 1 dòng kế toán). Tab "2. Chứng từ" vẫn
// giữ nguyên 1 dòng/1 hóa đơn (bind thẳng BulkReceiptLineItem). Dữ liệu gửi lên BE vẫn là Lines gốc
// (1 ReceiptEntry/1 SalesOrder) — dòng gộp không phải dữ liệu gửi đi.
//
// 2026-12-26 (kế toán: khách trả 1 phần CK, 1 phần TM → phiếu tiền mặt chỉ ghi phần TM): Số tiền dòng
// gộp SỬA ĐƯỢC. Số mới được chia vào các hóa đơn của khách theo thứ tự hóa đơn CŨ trước (Ngày chứng
// từ, rồi Số chứng từ), mỗi hóa đơn tối đa bằng Số chưa thu; hóa đơn không còn tiền chia = 0đ (lúc Cất
// bỏ qua). Nhập vượt tổng còn nợ thì phần dư dồn vào hóa đơn cuối để lúc Cất báo lỗi "vượt quá số còn
// nợ" rõ ràng thay vì âm thầm cắt bớt.
public sealed class BulkReceiptGroupedLine : ObservableObject
{
    private readonly List<BulkReceiptLineItem> _lines;
    private decimal _amount;
    private bool    _allocating;

    // Diễn giải luôn là chữ cố định "Thu tiền khách hàng" (khớp MISA) — 1 dòng gộp có thể đại diện
    // cho NHIỀU hóa đơn khác nhau.
    public string Description => "Thu tiền khách hàng";

    public int     CustomerId           { get; }
    public string  CustomerCode         { get; }
    public string  CustomerName         { get; }
    public string  DebitAccountDisplay  { get; }
    public string  CreditAccountDisplay { get; }
    // Các hóa đơn đang gộp trong dòng (vd "BH00045, BH00052") + NV bán hàng — cột thông tin thêm.
    public string  DocumentNumbers      { get; }
    public string  EmployeeNames        { get; }
    public decimal MaxAmount            => _lines.Sum(l => l.MaxAmount);

    public IReadOnlyList<BulkReceiptLineItem> Lines => _lines;

    public decimal Amount
    {
        get => _amount;
        set
        {
            if (_amount == value) return;
            _amount = value;
            OnPropertyChanged();
            Allocate(value);
        }
    }

    private BulkReceiptGroupedLine(List<BulkReceiptLineItem> lines)
    {
        _lines               = lines;
        var first            = lines[0];
        CustomerId           = first.CustomerId;
        CustomerCode         = first.CustomerCode;
        CustomerName         = first.CustomerName;
        DebitAccountDisplay  = first.DebitAccountDisplay;
        CreditAccountDisplay = first.CreditAccountDisplay;
        DocumentNumbers      = string.Join(", ", lines.Select(l => l.DocumentNumber));
        EmployeeNames        = string.Join(", ", lines.Select(l => l.EmployeeName)
                                                      .Where(n => !string.IsNullOrWhiteSpace(n)).Distinct());
        _amount              = lines.Sum(l => l.Amount);
    }

    public static List<BulkReceiptGroupedLine> FromLines(IEnumerable<BulkReceiptLineItem> lines) =>
        lines
            .GroupBy(l => l.CustomerId)
            .Select(g => new BulkReceiptGroupedLine(g.ToList()))
            .ToList();

    // Số tiền từng hóa đơn vừa đổi (sửa ở tab "2. Chứng từ") → cập nhật lại tổng hiển thị, KHÔNG chia lại.
    public void RefreshFromLines()
    {
        if (_allocating) return;
        var sum = _lines.Sum(l => l.Amount);
        if (_amount == sum) return;
        _amount = sum;
        OnPropertyChanged(nameof(Amount));
    }

    private void Allocate(decimal total)
    {
        var ordered = _lines.OrderBy(l => l.DocumentDate).ThenBy(l => l.DocumentNumber).ToList();
        if (ordered.Count == 0) return;

        _allocating = true;
        try
        {
            if (total < 0)
            {
                // Số âm: không chia — để nguyên ở hóa đơn đầu cho lúc Cất báo lỗi.
                ordered[0].Amount = total;
                foreach (var line in ordered.Skip(1)) line.Amount = 0;
                return;
            }

            var remaining = total;
            foreach (var line in ordered)
            {
                var take = Math.Min(remaining, line.MaxAmount);
                line.Amount = take;
                remaining  -= take;
            }
            if (remaining > 0) ordered[^1].Amount += remaining;
        }
        finally { _allocating = false; }
    }
}
