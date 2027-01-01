// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DesktopLamour.Features.HomePage.Sales.Domain.Models;
using DesktopLamour.Features.HomePage.Sales.ViewModels;
using DesktopLamour.Shared.Helpers;

namespace DesktopLamour.Features.HomePage.Sales.Views;

public partial class SalesOrderReportDetailView : UserControl
{
    // 2026-12-31: chuột phải tiêu đề cột → ẩn/hiện bất kỳ cột nào (giống báo cáo tổng hợp / MISA).
    // Lựa chọn nhớ trên máy (ReportColumnPreferences) — chung cho mọi "Sổ chi tiết bán hàng".
    private const string ReportKey = "SoChiTietBanHang";

    private readonly SalesOrderReportDetailViewModel _viewModel;

    public SalesOrderReportDetailView(SalesOrderReportDetailViewModel viewModel)
    {
        InitializeComponent();
        _viewModel  = viewModel;
        DataContext = viewModel;
        DataGridFooterSync.Attach(DetailGrid, FooterScroll);
        _viewModel.ExportColumnsProvider = GetVisibleExportColumns;
        UpdateColumnVisibility();
    }

    // Key theo Header (không theo binding path: "Diễn giải" và "Tên hàng" cùng bind ProductName).
    private static string ColumnKey(DataGridColumn column) => column.Header?.ToString() ?? "";

    // SĐT + Địa chỉ hiện sẵn (người dùng cần), Số lượng KM mặc định ẩn.
    private bool IsDefaultVisible(DataGridColumn column) => !ReferenceEquals(column, PromotionQuantityColumn);

    private void UpdateColumnVisibility()
    {
        foreach (var column in DetailGrid.Columns)
        {
            var visible = ReportColumnPreferences.IsVisible(ReportKey, ColumnKey(column), IsDefaultVisible(column));
            column.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    // Cột đang HIỆN, đúng thứ tự hiển thị — In/Xuất khẩu/Email/Zalo ra đúng bộ cột trên màn hình.
    private IReadOnlyList<ReportExportColumn> GetVisibleExportColumns() =>
        DetailGrid.Columns
            .Where(c => c.Visibility == Visibility.Visible)
            .OrderBy(c => c.DisplayIndex)
            .OfType<DataGridBoundColumn>()
            .Select(c => (Column: c, Path: (c.Binding as System.Windows.Data.Binding)?.Path?.Path))
            .Where(c => !string.IsNullOrEmpty(c.Path))
            .Select(c => new ReportExportColumn(c.Column.Header?.ToString() ?? "", c.Path!,
                c.Column.ActualWidth > 0 ? c.Column.ActualWidth : c.Column.Width.DisplayValue))
            .ToList();

    private void DetailGrid_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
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

        var menu    = new ContextMenu();
        var columns = DetailGrid.Columns.OrderBy(c => c.DisplayIndex).ToList();
        foreach (var column in columns)
        {
            var item = new MenuItem
            {
                Header           = column.Header?.ToString() ?? "",
                IsCheckable      = true,
                IsChecked        = column.Visibility == Visibility.Visible,
                StaysOpenOnClick = true,
            };
            var target = column;
            item.Click += (_, _) =>
            {
                // Không cho ẩn cột cuối cùng còn hiện — lưới trống hết cột thì không bấm lại được.
                if (!item.IsChecked && columns.Count(c => c.Visibility == Visibility.Visible) <= 1)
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

    private void DetailGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DetailGrid.SelectedItem is SalesOrderReportLineItem row && _viewModel.OpenOrderCommand.CanExecute(row))
            _viewModel.OpenOrderCommand.Execute(row);
    }
}
