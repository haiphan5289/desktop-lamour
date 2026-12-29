// Copyright © 2026 DesktopLamour. All rights reserved.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using DesktopLamour.Core.Diagnostics;
using DesktopLamour.Features.HomePage.Sales.Data.Services.Dtos;
using DesktopLamour.Features.HomePage.Sales.ViewModels;
using DesktopLamour.Shared.Controls;

namespace DesktopLamour.Features.HomePage.Sales.Views;

public partial class SalesOrderWindow : Window
{
    public SalesOrderViewModel ViewModel { get; }

    private SalesOrderResponseDto? _initialOrder;

    // Ghi sổ giờ KHÔNG còn tự đóng popup (xem SalesOrderViewModel.SaveAsync — chỉ gán CurrentOrder,
    // giữ popup mở để bấm "In" ngay, mirror SalesReturn cùng ngày). Vì vậy nút "Đóng"/X có thể đóng
    // popup sau khi đã lưu/bỏ ghi mà KHÔNG đi qua RequestClose (RequestClose giờ chỉ còn dùng cho
    // Delete/CreateThenHold) — phải tự nhớ đã lưu/bỏ ghi hay chưa để set DialogResult = true khi
    // đóng, nếu không SalesOrderListViewModel sẽ không reload danh sách (chỉ reload khi
    // ShowDialog() == true).
    private bool _hasSaved;

    public SalesOrderWindow(SalesOrderViewModel viewModel)
    {
        InitializeComponent();
        DesktopLamour.Shared.Helpers.DataGridFooterSync.Attach(LinesDataGrid, FooterScroll);
        ViewModel   = viewModel;
        DataContext = viewModel;
        viewModel.RequestClose += () => { if (IsVisible) DialogResult = true; };
        viewModel.OrderSaved   += () => _hasSaved = true;

        // Chọn xong 1 sản phẩm trong AppSearchableComboBox (Mã hàng/Tên hàng) → CommitEdit ngay
        // cho cả dòng, không đợi user bấm ra ngoài — tránh các cột tự điền (ĐVT/Đơn giá/TK...)
        // trông như chưa cập nhật vì dòng vẫn còn ở trạng thái edit của riêng cell Mã/Tên hàng.
        // Trì hoãn qua Dispatcher (ContextIdle) — gọi CommitEdit ngay trong lúc WPF còn đang xử lý
        // click chọn item (PreviewMouseDown) dễ đụng vào state máy edit nội bộ của DataGrid.
        LinesDataGrid.AddHandler(AppSearchableComboBox.SelectionCommittedEvent,
            new RoutedEventHandler((_, _) => Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.ContextIdle,
                new Action(() => LinesDataGrid.CommitEdit(DataGridEditingUnit.Row, true)))));

        // Dòng Trừ cọc hoãn tính lại tổng tới khi gõ xong — bắt lúc ô rời chế độ edit để tính 1 lần.
        // BeginInvoke(Background) để value của ô đã push vào model xong trước khi RecalculateTotals chạy.
        LinesDataGrid.CellEditEnding += (_, _) => Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Background,
            new Action(ViewModel.RecalculateTotalsAfterCommit));
    }

    public void Initialize(SalesOrderResponseDto? order, bool isFromWarehouseExport = false, bool isReadOnly = false)
    {
        _initialOrder = order;
        ViewModel.IsFromWarehouseExport = isFromWarehouseExport;
        ViewModel.IsReadOnly            = isReadOnly;
        ViewModel.IsViewOnlyMode        = isReadOnly;
    }

    // Cho phép Trước/Sau/Thêm duyệt ngay trong popup khi mở từ 1 danh sách đã tải sẵn (vd.
    // SalesOrderListViewModel.SalesOrders) — không gọi thì Trước/Sau chỉ là no-op (xem
    // SalesOrderViewModel.SetSiblingContext).
    public void SetSiblingContext(IReadOnlyList<SalesOrderResponseDto> siblings, int currentIndex)
        => ViewModel.SetSiblingContext(siblings, currentIndex);

    protected override async void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        PerfLog.Write("SalesOrderWindow: đã hiện lên màn hình, bắt đầu nạp danh mục (khách/NV/sản phẩm/kho)");
        try
        {
            await ViewModel.InitializeAsync(_initialOrder);
            PerfLog.Write($"SalesOrderWindow: nạp danh mục xong sau {sw.ElapsedMilliseconds} ms");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải dữ liệu: {ex.Message}", "Lỗi",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (ViewModel.IsDirty && DialogResult is null)
        {
            var result = MessageBox.Show(
                "Bạn có chắc muốn đóng? Dữ liệu chưa lưu sẽ bị mất.",
                "Xác nhận đóng",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes) { e.Cancel = true; return; }
        }

        if (_hasSaved && DialogResult is null) DialogResult = true;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
        => Close();

    // 2026-12-18: ô sửa "Tên in" của cột Tên hàng (dòng đã có sản phẩm) — chỉ đổi tên hiển thị/in,
    // không lưu BE. Gõ trùng tên sản phẩm gốc ⇒ bỏ tuỳ chỉnh.
    private void PrintNameBox_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb && tb.Visibility == Visibility.Visible)
        {
            tb.Focus();
            tb.SelectAll();
        }
    }

    private void PrintNameBox_LostFocus(object sender, RoutedEventArgs e) => CommitPrintName(sender);

    private void PrintNameBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) CommitPrintName(sender);
    }

    private static void CommitPrintName(object sender)
    {
        if (sender is not TextBox { DataContext: DesktopLamour.Features.HomePage.Sales.Domain.Models.SalesOrderLineItem line } tb)
            return;
        var text = tb.Text.Trim();
        line.PrintName = text.Length == 0 || text == line.ProductName ? null : text;
    }
}
