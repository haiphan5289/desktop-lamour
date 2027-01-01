// Copyright © 2026 DesktopLamour. All rights reserved.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DesktopLamour.Features.HomePage.Sales.Domain.Models;
using DesktopLamour.Features.HomePage.Sales.ViewModels;
using DesktopLamour.Shared.Helpers;

namespace DesktopLamour.Features.HomePage.Sales.Views;

public partial class SalesOrderReportView : UserControl
{
    private readonly SalesOrderReportViewModel _viewModel;

    public SalesOrderReportView(SalesOrderReportViewModel viewModel)
    {
        InitializeComponent();
        _viewModel  = viewModel;
        DataContext = viewModel;
        DataGridFooterSync.Attach(ReportGrid, FooterScroll);

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateColumnVisibility();
        UpdateColumnHeaders();
        _viewModel.ExportColumnsProvider = GetVisibleExportColumns;
    }

    // Cột đang HIỆN trên lưới, đúng thứ tự hiển thị (kể cả khi người dùng kéo đổi chỗ cột) — để
    // file Excel xuất ra khớp màn hình.
    private IReadOnlyList<ReportExportColumn> GetVisibleExportColumns() =>
        ReportGrid.Columns
            .Where(c => c.Visibility == Visibility.Visible)
            .OrderBy(c => c.DisplayIndex)
            .OfType<DataGridBoundColumn>()
            .Select(c => (Header: c.Header?.ToString() ?? "", Path: (c.Binding as System.Windows.Data.Binding)?.Path?.Path))
            .Where(c => !string.IsNullOrEmpty(c.Path))
            .Select(c => new ReportExportColumn(c.Header, c.Path!))
            .ToList();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SalesOrderReportViewModel.IsUnitColumnVisible)
                           or nameof(SalesOrderReportViewModel.IsCustomerGroupColumnVisible)
                           or nameof(SalesOrderReportViewModel.IsOuterColumnVisible)
                           or nameof(SalesOrderReportViewModel.IsProfitColumnsVisible)
                           or nameof(SalesOrderReportViewModel.IsMiddleColumnVisible)
                           or nameof(SalesOrderReportViewModel.IsCustomerAddressColumnsVisible)
                           or nameof(SalesOrderReportViewModel.IsPhoneColumnAvailable)
                           or nameof(SalesOrderReportViewModel.IsAddressColumnAvailable)
                           or nameof(SalesOrderReportViewModel.IsPromotionColumnAvailable)
                           or nameof(SalesOrderReportViewModel.CurrentFilter))
            UpdateColumnVisibility();
        if (e.PropertyName is nameof(SalesOrderReportViewModel.InnerCodeLabel)
                           or nameof(SalesOrderReportViewModel.InnerNameLabel)
                           or nameof(SalesOrderReportViewModel.OuterCodeLabel)
                           or nameof(SalesOrderReportViewModel.OuterNameLabel))
            UpdateColumnHeaders();
    }

    // 2026-12-31: cột hiện = (report này CÓ cột đó) VÀ (người dùng đang tích hiện cột đó ở menu chuột
    // phải tiêu đề cột — giống MISA). Lựa chọn nhớ theo từng loại báo cáo trên máy này
    // (ReportColumnPreferences). Cột mới SĐT/Địa chỉ/Số lượng KM mặc định ẩn, mọi cột khác mặc định hiện.
    private string ReportKey => _viewModel.CurrentFilter?.ReportType ?? SalesOrderReportTypes.ByProduct;

    private static string ColumnKey(DataGridColumn column) =>
        (column as DataGridBoundColumn)?.Binding is System.Windows.Data.Binding b ? b.Path.Path : column.Header?.ToString() ?? "";

    private bool IsDefaultVisible(DataGridColumn column) =>
        column != PhoneColumn && column != AddressColumn && column != PromotionQuantityColumn;

    // Report đang chọn có cột này không — theo bảng cấu hình cột của từng loại báo cáo (ViewModel).
    private bool IsAvailable(DataGridColumn column)
    {
        // Số lượng bán/SL trả lại chỉ có ý nghĩa khi report có dimension Mặt hàng — đi cùng ĐVT
        // (IsUnitColumnVisible), khớp bộ cột MISA của report "theo nhân viên và khách hàng".
        if (column == UnitColumn || column == QuantitySoldColumn || column == ReturnQuantityColumn)
            return _viewModel.IsUnitColumnVisible;
        if (column == PromotionQuantityColumn)  return _viewModel.IsPromotionColumnAvailable;
        if (column == PhoneColumn)              return _viewModel.IsPhoneColumnAvailable;
        if (column == AddressColumn)            return _viewModel.IsAddressColumnAvailable;
        if (column == CustomerGroupNameColumn)  return _viewModel.IsCustomerGroupColumnVisible;
        // OuterCode/OuterName chỉ ẩn khi report gom nhóm dạng cây (danh tính NGOÀI đã nằm ở header nhóm).
        if (column == OuterCodeColumn || column == OuterNameColumn) return _viewModel.IsOuterColumnVisible;
        // Tiền vốn/Lãi gộp/Tỷ lệ lãi gộp (%) — ẩn ở report "Mặt hàng" đơn thuần.
        if (column == CostAmountColumn || column == GrossProfitColumn || column == GrossProfitRateColumn)
            return _viewModel.IsProfitColumnsVisible;
        // "Tên khách hàng" (dimension GIỮA) — chỉ report 3 chiều cố định.
        if (column == MiddleNameColumn) return _viewModel.IsMiddleColumnVisible;
        // Tỉnh/Thành phố · Quận/Huyện · Xã/Phường — chỉ report "Khách hàng" đơn thuần.
        if (column == CustomerProvinceColumn || column == CustomerDistrictColumn || column == CustomerWardColumn)
            return _viewModel.IsCustomerAddressColumnsVisible;
        return true;
    }

    private void UpdateColumnVisibility()
    {
        foreach (var column in ReportGrid.Columns)
        {
            var visible = IsAvailable(column)
                && ReportColumnPreferences.IsVisible(ReportKey, ColumnKey(column), IsDefaultVisible(column));
            column.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    // Chuột phải vào tiêu đề cột → danh sách các cột của báo cáo này, tích để hiện / bỏ tích để ẩn.
    // Chuột phải trong ô Lọc... thì để nguyên menu Cắt/Dán của ô nhập.
    private void ReportGrid_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        DataGridColumnHeader? header = null;
        for (var d = source; d is not null; d = VisualTreeHelper.GetParent(d))
        {
            if (d is TextBox) return;
            if (d is DataGridColumnHeader h) { header = h; break; }
            if (d is DataGridRow or DataGrid) return;
        }
        if (header is null) return;

        var menu = new ContextMenu();
        var available = ReportGrid.Columns.Where(IsAvailable).OrderBy(c => c.DisplayIndex).ToList();
        foreach (var column in available)
        {
            var item = new MenuItem
            {
                Header      = column.Header?.ToString() ?? "",
                IsCheckable = true,
                IsChecked   = column.Visibility == Visibility.Visible,
                StaysOpenOnClick = true,
            };
            var target = column;
            item.Click += (_, _) =>
            {
                // Không cho ẩn cột cuối cùng còn hiện — lưới trống hết cột thì không bấm lại được.
                if (!item.IsChecked && available.Count(c => c.Visibility == Visibility.Visible) <= 1)
                {
                    item.IsChecked = true;
                    return;
                }
                ReportColumnPreferences.SetVisible(ReportKey, ColumnKey(target), item.IsChecked);
                UpdateColumnVisibility();
            };
            menu.Items.Add(item);
        }
        menu.PlacementTarget = header;
        menu.IsOpen = true;
        e.Handled = true;
    }

    // "Mã hàng"/"Tên hàng" là header cứng trong XAML nhưng dữ liệu là danh tính của dimension
    // TRONG của report type đang chọn (mặt hàng/khách hàng/nhân viên) — đổi header đúng theo đó
    // thay vì luôn hiện "Mã hàng"/"Tên hàng" dù đang xem dữ liệu nhân viên/khách hàng. Cột NGOÀI
    // ("Mã NV"/"Tên NV") chỉ có header khi report 2 chiều — rỗng thì cứ để mặc định, cột đã ẩn.
    private void UpdateColumnHeaders()
    {
        ProductCodeColumn.Header = _viewModel.InnerCodeLabel;
        ProductNameColumn.Header = _viewModel.InnerNameLabel;
        if (_viewModel.IsOuterColumnVisible)
        {
            OuterCodeColumn.Header = _viewModel.OuterCodeLabel;
            OuterNameColumn.Header = _viewModel.OuterNameLabel;
        }
    }

    private void ReportGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ReportGrid.SelectedItem is ReportDisplayRow row && _viewModel.DrillDownCommand.CanExecute(row))
            _viewModel.DrillDownCommand.Execute(row);
    }
}
