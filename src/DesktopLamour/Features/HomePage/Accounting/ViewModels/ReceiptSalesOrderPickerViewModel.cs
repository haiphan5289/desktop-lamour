// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopLamour.Core.ViewModels;
using DesktopLamour.Features.HomePage.Accounting.Data.Services.Dtos;
using DesktopLamour.Features.HomePage.Accounting.Domain.Models;

namespace DesktopLamour.Features.HomePage.Accounting.ViewModels;

// 2026-12-26 — popup chọn hóa đơn bán hàng cho ô "Tham chiếu" của Phiếu thu thường (khớp MISA: chọn
// khách hàng → Tham chiếu ra các hóa đơn BH... của khách đó). Chỉ là bộ chọn: ReceiptViewModel nạp
// sẵn danh sách hóa đơn còn nợ của khách, popup cho tick, "Đồng ý" trả về các dòng đang tick.
public partial class ReceiptSalesOrderPickerViewModel : ViewModelBase
{
    public event Action<bool>? RequestClose;

    public ObservableCollection<OutstandingSalesOrderCheckItem> Items { get; } = new();

    [ObservableProperty] private string  _customerName = string.Empty;
    [ObservableProperty] private bool    _hasItems;
    [ObservableProperty] private bool    _areAllSelected;
    [ObservableProperty] private decimal _selectedTotal;
    [ObservableProperty] private string  _lineSummary = string.Empty;

    public IReadOnlyList<OutstandingSalesOrderCheckItem> SelectedItems =>
        Items.Where(i => i.IsSelected).ToList();

    // orders: hóa đơn còn nợ của khách (RemainingAmount đã cộng lại phần phiếu đang sửa đã thu);
    // preselectedIds: hóa đơn phiếu đang gắn sẵn → tick sẵn.
    public void Initialize(string customerName, IEnumerable<OutstandingSalesOrderDto> orders, ISet<int> preselectedIds)
    {
        CustomerName = customerName;
        Items.Clear();
        foreach (var order in orders)
        {
            var item = new OutstandingSalesOrderCheckItem(order) { IsSelected = preselectedIds.Contains(order.SalesOrderId) };
            item.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(OutstandingSalesOrderCheckItem.IsSelected))
                    RecalculateSelection();
            };
            Items.Add(item);
        }
        HasItems = Items.Count > 0;
        RecalculateSelection();
    }

    partial void OnAreAllSelectedChanged(bool value)
    {
        // Bỏ qua khi chính RecalculateSelection đồng bộ lại ô "chọn tất cả" (tránh bỏ tick hàng loạt
        // chỉ vì người dùng bỏ tick 1 dòng).
        if (_syncingSelectAll) return;
        foreach (var item in Items) item.IsSelected = value;
        RecalculateSelection();
    }

    private bool _syncingSelectAll;

    private void RecalculateSelection()
    {
        var selected = Items.Where(i => i.IsSelected).ToList();
        SelectedTotal = selected.Sum(i => i.RemainingAmount);
        LineSummary   = $"Đã chọn {selected.Count}/{Items.Count} chứng từ";

        _syncingSelectAll = true;
        AreAllSelected    = Items.Count > 0 && selected.Count == Items.Count;
        _syncingSelectAll = false;
    }

    [RelayCommand]
    private void Confirm() => RequestClose?.Invoke(true);
}
