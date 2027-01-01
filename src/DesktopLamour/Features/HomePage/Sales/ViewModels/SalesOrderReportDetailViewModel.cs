// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopLamour.Core.Diagnostics;
using DesktopLamour.Core.Navigation;
using DesktopLamour.Core.ViewModels;
using DesktopLamour.Features.HomePage.Sales.Data.Services.Dtos;
using DesktopLamour.Features.HomePage.Sales.Domain.Models;
using DesktopLamour.Features.HomePage.Sales.Domain.UseCases;
using DesktopLamour.Features.HomePage.Sales.Views;
using DesktopLamour.Shared.Helpers;
using DesktopLamour.Shared.Models;
using Microsoft.Win32;

namespace DesktopLamour.Features.HomePage.Sales.ViewModels;

// Drill-down target from SalesOrderReportViewModel — shows the raw sales lines behind
// one summary row (e.g. one customer, one product) instead of the aggregated total.
public partial class SalesOrderReportDetailViewModel : ViewModelBase, INavigationParameterAware
{
    private readonly IGetSalesOrderReportUseCase _getReport;
    private readonly INavigationService          _navigationService;
    private readonly IGetSalesOrderByIdUseCase   _getOrderById;
    private readonly Func<SalesOrderWindow>      _salesOrderWindowFactory;

    [ObservableProperty] private bool   _isLoading;
    [ObservableProperty] private bool   _hasError;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private bool   _hasLines;
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _filterSummary = "";
    [ObservableProperty] private int    _rowCount;

    // 2026-09-18: khi drill từ report 1 chiều "Nhân viên", MISA đổi hẳn tiêu đề cửa sổ thành "SỔ CHI
    // TIẾT BÁN HÀNG THEO NHÂN VIÊN" (ảnh mẫu xác nhận) thay vì tiêu đề chung. Các biến thể khác
    // (Khách hàng/Mặt hàng 1 chiều, mọi report 2-3 chiều) CHƯA có ảnh mẫu xác nhận nên vẫn giữ tiêu
    // đề chung — tránh đoán mò lặp lại sai lầm đã gặp ở SalesOrderReportViewModel.
    [ObservableProperty] private string _reportTitle = "SỔ CHI TIẾT BÁN HÀNG";

    // 2026-09-18: khớp mẫu MISA — 1 dòng subtitle duy nhất "{Title}; {FilterSummary}" thay vì 2
    // label riêng như trước.
    public string Subtitle => string.IsNullOrWhiteSpace(Title) ? FilterSummary : $"{Title}; {FilterSummary}";
    partial void OnTitleChanged(string value)         => OnPropertyChanged(nameof(Subtitle));
    partial void OnFilterSummaryChanged(string value) => OnPropertyChanged(nameof(Subtitle));

    [ObservableProperty] private int     _totalQuantity;
    [ObservableProperty] private decimal _totalSalesAmount;
    [ObservableProperty] private decimal _totalDiscountAmount;
    [ObservableProperty] private int     _totalReturnQuantity;
    [ObservableProperty] private decimal _totalReturnValue;
    [ObservableProperty] private decimal _totalPriceReduction;
    [ObservableProperty] private int     _totalPromotionQuantity;

    // ── Per-column filter row, embedded directly in each header (no popup) ─────
    // Text columns: plain textbox, case-insensitive Contains against the cell's displayed text.
    // Date/numeric columns: an operator combo (=, ≤, ...) + a typed value, shown side by side.
    // Items always holds the FILTERED subset — Print/Xuất Excel/Email/Zalo iterate Items too, so
    // they automatically reflect the active filters without any extra wiring.
    [ObservableProperty] private string _filterDocumentNumber = string.Empty;
    [ObservableProperty] private string _filterDescription    = string.Empty;
    [ObservableProperty] private string _filterCustomerCode   = string.Empty;
    [ObservableProperty] private string _filterCustomerName   = string.Empty;
    [ObservableProperty] private string _filterProductCode    = string.Empty;
    [ObservableProperty] private string _filterProductName    = string.Empty;
    [ObservableProperty] private string _filterLineDescription = string.Empty;
    [ObservableProperty] private string _filterUnit           = string.Empty;
    [ObservableProperty] private string _filterEmployeeName   = string.Empty;
    [ObservableProperty] private string _filterCustomerPhone   = string.Empty;
    [ObservableProperty] private string _filterCustomerAddress = string.Empty;

    partial void OnFilterDocumentNumberChanged(string value) => ApplyFilters();
    partial void OnFilterDescriptionChanged(string value)    => ApplyFilters();
    partial void OnFilterCustomerCodeChanged(string value)   => ApplyFilters();
    partial void OnFilterCustomerNameChanged(string value)   => ApplyFilters();
    partial void OnFilterProductCodeChanged(string value)    => ApplyFilters();
    partial void OnFilterProductNameChanged(string value)    => ApplyFilters();
    partial void OnFilterUnitChanged(string value)           => ApplyFilters();
    partial void OnFilterLineDescriptionChanged(string value) => ApplyFilters();
    partial void OnFilterEmployeeNameChanged(string value)   => ApplyFilters();
    partial void OnFilterCustomerPhoneChanged(string value)   => ApplyFilters();
    partial void OnFilterCustomerAddressChanged(string value) => ApplyFilters();

    public DateColumnFilter AccountingDateFilter { get; } = new();
    public DateColumnFilter DocumentDateFilter   { get; } = new();

    public NumericColumnFilter QuantityFilter       { get; } = new();
    public NumericColumnFilter UnitPriceFilter      { get; } = new();
    public NumericColumnFilter SalesAmountFilter    { get; } = new();
    public NumericColumnFilter DiscountAmountFilter { get; } = new();
    public NumericColumnFilter ReturnQuantityFilter { get; } = new();
    public NumericColumnFilter ReturnValueFilter    { get; } = new();
    public NumericColumnFilter PriceReductionFilter { get; } = new();
    public NumericColumnFilter PromotionQuantityFilter { get; } = new();

    private void WireColumnFilters()
    {
        AccountingDateFilter.Changed = ApplyFilters;
        DocumentDateFilter.Changed   = ApplyFilters;
        QuantityFilter.Changed       = ApplyFilters;
        UnitPriceFilter.Changed      = ApplyFilters;
        SalesAmountFilter.Changed    = ApplyFilters;
        DiscountAmountFilter.Changed = ApplyFilters;
        ReturnQuantityFilter.Changed = ApplyFilters;
        ReturnValueFilter.Changed    = ApplyFilters;
        PriceReductionFilter.Changed = ApplyFilters;
        PromotionQuantityFilter.Changed = ApplyFilters;
    }

    [RelayCommand]
    private void ClearFilters()
    {
        FilterDocumentNumber = FilterDescription = FilterCustomerCode = FilterCustomerName =
            FilterProductCode = FilterProductName = FilterUnit = FilterEmployeeName =
            FilterLineDescription = FilterCustomerPhone = FilterCustomerAddress = string.Empty;

        AccountingDateFilter.Operator = FilterOperator.Equal;
        AccountingDateFilter.Value    = null;
        DocumentDateFilter.Operator   = FilterOperator.Equal;
        DocumentDateFilter.Value      = null;

        foreach (var f in new[] { QuantityFilter, UnitPriceFilter, SalesAmountFilter, DiscountAmountFilter, ReturnQuantityFilter, ReturnValueFilter, PriceReductionFilter, PromotionQuantityFilter })
        {
            f.Operator  = FilterOperator.LessOrEqual;
            f.ValueText = string.Empty;
        }
    }

    public ObservableCollection<SalesOrderReportLineItem> Items { get; } = new();

    // Full unfiltered dataset from the last LoadAsync — Items is derived from this via ApplyFilters.
    private List<SalesOrderReportLineItem> _allItems = new();

    private SalesOrderDetailFilter? _filter;

    public SalesOrderReportDetailViewModel(
        IGetSalesOrderReportUseCase getReport,
        INavigationService          navigationService,
        IGetSalesOrderByIdUseCase   getOrderById,
        Func<SalesOrderWindow>      salesOrderWindowFactory)
    {
        _getReport               = getReport;
        _navigationService       = navigationService;
        _getOrderById            = getOrderById;
        _salesOrderWindowFactory = salesOrderWindowFactory;

        WireColumnFilters();
    }

    private static readonly TimeSpan FetchOrderTimeout = TimeSpan.FromSeconds(15);

    // Double-click 1 dòng trong "Sổ chi tiết bán hàng" → mở lại popup "Chứng từ bán hàng" ở chế
    // độ chỉ xem (IsReadOnly=true) — xem code-behind DetailGrid_MouseDoubleClick.
    [RelayCommand]
    private async Task OpenOrderAsync(SalesOrderReportLineItem? row, CancellationToken ct = default)
    {
        if (row is null) return;

        // 2026-12-02: dòng hàng bán bị trả lại có OrderId là Id chứng từ TRẢ LẠI (BTL...), không phải
        // SalesOrder — gọi GetOrderById với Id đó sẽ mở nhầm/ không tìm thấy chứng từ bán hàng.
        if (row.IsReturn)
        {
            MessageBox.Show(
                $"'{row.DocumentNumber}' là chứng từ hàng bán bị trả lại — chưa mở được từ Sổ chi tiết bán hàng.\n" +
                "Vui lòng mở trong mục Hàng bán bị trả lại.",
                "Chứng từ hàng bán bị trả lại", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // 2026-11-15: người dùng báo nhấp đúp → hộp "Đang tải..." xoay 10–30 giây rồi popup mới mở, trông
        // như app đơ. Trước đây (1) chờ BE tối đa 30 giây của HttpClient mới báo lỗi, (2) overlay còn bật
        // suốt lúc popup đang mở (tắt ở finally SAU KHI popup đóng). Nay: chờ tối đa FetchTimeout rồi báo
        // lỗi rõ ràng, tắt overlay ngay trước ShowDialog, và ghi mốc thời gian từng bước vào PerfLog để
        // biết bước nào chậm (BE trả chứng từ, hay dựng popup).
        var sw = Stopwatch.StartNew();
        PerfLog.Write($"OpenOrder {row.DocumentNumber} (id={row.OrderId}): bắt đầu");
        IsLoading = true;
        try
        {
            SalesOrderResponseDto? order;
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                cts.CancelAfter(FetchOrderTimeout);
                order = await _getOrderById.ExecuteAsync(row.OrderId, cts.Token);
            }
            PerfLog.Write($"OpenOrder {row.DocumentNumber}: BE trả chứng từ sau {sw.ElapsedMilliseconds} ms (found={order is not null})");

            if (order is null)
            {
                MessageBox.Show($"Không tìm thấy chứng từ '{row.DocumentNumber}'.", "Không tìm thấy",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var window = _salesOrderWindowFactory();
            window.Initialize(order, isReadOnly: true);
            PerfLog.Write($"OpenOrder {row.DocumentNumber}: dựng popup xong sau {sw.ElapsedMilliseconds} ms, chuẩn bị ShowDialog");

            IsLoading = false; // tắt overlay trước khi popup mở, không để hộp xoay phủ suốt lúc popup hiện
            window.ShowDialog();
            PerfLog.Write($"OpenOrder {row.DocumentNumber}: popup đã đóng sau {sw.ElapsedMilliseconds} ms");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            PerfLog.Write($"OpenOrder {row.DocumentNumber}: QUÁ {FetchOrderTimeout.TotalSeconds:0}s chờ BE ({sw.ElapsedMilliseconds} ms)");
            MessageBox.Show(
                $"Máy chủ phản hồi quá chậm (hơn {FetchOrderTimeout.TotalSeconds:0} giây) nên chưa mở được chứng từ '{row.DocumentNumber}'.\n" +
                "Vui lòng kiểm tra kết nối tới máy chủ rồi thử lại.",
                "Máy chủ phản hồi chậm", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            PerfLog.Write($"OpenOrder {row.DocumentNumber}: LỖI sau {sw.ElapsedMilliseconds} ms — {ex.GetType().Name}: {ex.Message}");
            MessageBox.Show($"Không thể tải chứng từ: {ex.Message}", "Lỗi",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { IsLoading = false; }
    }

    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is not SalesOrderDetailFilter filter) return;
        _filter        = filter;
        Title          = filter.Title;
        FilterSummary  = BuildFilterSummary(filter);
        ReportTitle    = filter.SourceReportType == SalesOrderReportTypes.ByEmployee
            ? "SỔ CHI TIẾT BÁN HÀNG THEO NHÂN VIÊN"
            : "SỔ CHI TIẾT BÁN HÀNG";
        _ = LoadAsync();
    }

    // 2026-09-18: gộp "Từ ngày X" + "đến ngày Y" thành 1 cụm liền mạch (khớp mẫu MISA "Từ ngày
    // 01/9/2026 đến ngày 14/9/2026") thay vì 2 phần nối bằng "·" như trước — "·" chỉ còn dùng để
    // ngăn cách cụm ngày với các filter khác (ĐVT/Nhóm VTHH) khi có.
    private static string BuildFilterSummary(SalesOrderDetailFilter filter)
    {
        var parts = new List<string>();
        if (filter.FromDate.HasValue && filter.ToDate.HasValue)
            parts.Add($"Từ ngày {filter.FromDate.Value:dd/M/yyyy} đến ngày {filter.ToDate.Value:dd/M/yyyy}");
        else if (filter.FromDate.HasValue)
            parts.Add($"Từ ngày {filter.FromDate.Value:dd/M/yyyy}");
        else if (filter.ToDate.HasValue)
            parts.Add($"đến ngày {filter.ToDate.Value:dd/M/yyyy}");
        if (!string.IsNullOrWhiteSpace(filter.Unit))     parts.Add($"ĐVT: {filter.Unit}");
        if (!string.IsNullOrWhiteSpace(filter.Category)) parts.Add($"Nhóm VTHH: {filter.Category}");
        return parts.Count > 0 ? string.Join(" · ", parts) : "Tất cả chứng từ";
    }

    private async Task LoadAsync()
    {
        if (_filter is not { } filter) return;

        IsLoading    = true;
        HasError     = false;
        ErrorMessage = string.Empty;
        try
        {
            var productIds = filter.ProductId.HasValue ? new[] { filter.ProductId.Value } : null;
            var lines = await _getReport.ExecuteAsync(
                productIds, filter.EmployeeId, filter.CustomerId,
                filter.Unit, filter.Category, filter.FromDate, filter.ToDate);

            _allItems = lines.OrderByDescending(l => l.AccountingDate)
                .Select(SalesOrderReportLineItem.FromDto)
                .ToList();

            ApplyFilters();
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = $"Không thể tải dữ liệu: {ex.Message}";
        }
        finally { IsLoading = false; }
    }

    // Re-derives Items (and the footer totals) from _allItems using the active column filters.
    private void ApplyFilters()
    {
        Items.Clear();
        foreach (var item in _allItems.Where(MatchesAllFilters))
            Items.Add(item);

        HasLines        = Items.Count > 0;
        RowCount        = Items.Count;
        TotalQuantity       = Items.Sum(i => i.Quantity);
        TotalSalesAmount    = Items.Sum(i => i.SalesAmount);
        TotalDiscountAmount = Items.Sum(i => i.DiscountAmount);
        TotalReturnQuantity = Items.Sum(i => i.ReturnQuantity);
        TotalReturnValue    = Items.Sum(i => i.ReturnValue);
        TotalPriceReduction = Items.Sum(i => i.PriceReductionValue);
        TotalPromotionQuantity = Items.Sum(i => i.PromotionQuantity);
    }

    private bool MatchesAllFilters(SalesOrderReportLineItem item)
        => AccountingDateFilter.Matches(item.AccountingDate)
        && DocumentDateFilter.Matches(item.DocumentDate)
        && Matches(FilterDocumentNumber, item.DocumentNumber)
        && Matches(FilterDescription, item.Description ?? "")
        && Matches(FilterCustomerCode, item.CustomerCode)
        && Matches(FilterCustomerName, item.CustomerName)
        && Matches(FilterProductCode, item.ProductCode)
        && Matches(FilterProductName, item.ProductName)
        && Matches(FilterLineDescription, item.ProductName)   // cột "Diễn giải" hiển thị Tên hàng
        && Matches(FilterUnit, item.Unit)
        && Matches(FilterEmployeeName, item.EmployeeName ?? "")
        && Matches(FilterCustomerPhone, item.CustomerPhone)
        && Matches(FilterCustomerAddress, item.CustomerAddress)
        && PromotionQuantityFilter.Matches(item.PromotionQuantity)
        && QuantityFilter.Matches(item.Quantity)
        && UnitPriceFilter.Matches(item.UnitPrice)
        && SalesAmountFilter.Matches(item.SalesAmount)
        && DiscountAmountFilter.Matches(item.DiscountAmount)
        && ReturnQuantityFilter.Matches(item.ReturnQuantity)
        && ReturnValueFilter.Matches(item.ReturnValue)
        && PriceReductionFilter.Matches(item.PriceReductionValue);

    private static bool Matches(string filter, string cellText)
        => string.IsNullOrWhiteSpace(filter)
        || cellText.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase);

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    [RelayCommand]
    private void DismissError() => HasError = false;

    [RelayCommand]
    private void Print()
    {
        var document = BuildReportDocument();

        var printDialog = new PrintDialog();
        if (printDialog.ShowDialog() != true) return;

        document.PageHeight  = printDialog.PrintableAreaHeight;
        document.PageWidth   = printDialog.PrintableAreaWidth;
        document.PagePadding = new Thickness(30);
        document.ColumnWidth = printDialog.PrintableAreaWidth;

        IDocumentPaginatorSource paginatorSource = document;
        printDialog.PrintDocument(paginatorSource.DocumentPaginator, $"Sổ chi tiết bán hàng - {Title}");
    }

    [RelayCommand]
    private void ExportExcel()
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Filter   = "Excel Files|*.xlsx",
                FileName = $"SoChiTietBanHang_{DateTime.Now:yyyyMMdd}.xlsx",
            };
            if (dialog.ShowDialog() != true) return;

            using var workbook = BuildWorkbook();
            workbook.SaveAs(dialog.FileName);

            MessageBox.Show("Đã xuất file thành công.", "Xuất Excel",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Xuất Excel thất bại", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private void SendEmail()
    {
        try
        {
            using var workbook = BuildWorkbook();
            var path = ReportSharingHelper.SaveWorkbookToTempFile(workbook, "SoChiTietBanHang");
            ReportSharingHelper.RevealInExplorer(path);
            ReportSharingHelper.OpenMailClient(
                $"Sổ chi tiết bán hàng - {Title}",
                $"File báo cáo đã được lưu tại:\n{path}\n\nVui lòng đính kèm file này vào email trước khi gửi.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Gửi Email thất bại", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private void SendZalo()
    {
        try
        {
            using var workbook = BuildWorkbook();
            var path = ReportSharingHelper.SaveWorkbookToTempFile(workbook, "SoChiTietBanHang");
            ReportSharingHelper.RevealInExplorer(path);
            ReportSharingHelper.OpenZaloApp();

            MessageBox.Show("Đã mở Zalo và thư mục chứa file báo cáo. Vui lòng kéo-thả file để đính kèm.",
                "Gửi Zalo", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Gửi Zalo thất bại", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // 2026-12-31: In / Xuất khẩu / Email / Zalo lấy đúng các cột ĐANG HIỆN trên lưới (View cấp qua
    // ExportColumnsProvider, theo DisplayIndex) và đúng các dòng đang hiện sau lọc (Items) — giống
    // báo cáo tổng hợp. Excel theo mẫu MISA: tiêu đề, dòng kỳ báo cáo, tiêu đề cột nền xanh, dòng tổng.
    public Func<IReadOnlyList<ReportExportColumn>>? ExportColumnsProvider { get; set; }

    private static readonly ReportExportColumn[] FallbackExportColumns =
    {
        new("Ngày hạch toán", nameof(SalesOrderReportLineItem.AccountingDate), 135),
        new("Ngày chứng từ", nameof(SalesOrderReportLineItem.DocumentDate), 135),
        new("Số chứng từ", nameof(SalesOrderReportLineItem.DocumentNumber), 100),
        new("Diễn giải chung", nameof(SalesOrderReportLineItem.Description), 180),
        new("Mã khách hàng", nameof(SalesOrderReportLineItem.CustomerCode), 110),
        new("Tên khách hàng", nameof(SalesOrderReportLineItem.CustomerName), 150),
        new("Số điện thoại", nameof(SalesOrderReportLineItem.CustomerPhone), 120),
        new("Địa chỉ", nameof(SalesOrderReportLineItem.CustomerAddress), 220),
        new("Mã hàng", nameof(SalesOrderReportLineItem.ProductCode), 90),
        new("Tên hàng", nameof(SalesOrderReportLineItem.ProductName), 220),
        new("ĐVT", nameof(SalesOrderReportLineItem.Unit), 70),
        new("Tổng số lượng bán", nameof(SalesOrderReportLineItem.Quantity), 120),
        new("Đơn giá", nameof(SalesOrderReportLineItem.UnitPrice), 120),
        new("Doanh số bán", nameof(SalesOrderReportLineItem.SalesAmount), 130),
        new("Chiết khấu", nameof(SalesOrderReportLineItem.DiscountAmount), 130),
        new("Tổng số lượng trả lại", nameof(SalesOrderReportLineItem.ReturnQuantity), 160),
        new("Giá trị trả lại", nameof(SalesOrderReportLineItem.ReturnValue), 130),
        new("Giá trị giảm giá", nameof(SalesOrderReportLineItem.PriceReductionValue), 140),
        new("Tên nhân viên bán hàng", nameof(SalesOrderReportLineItem.EmployeeName), 200),
    };

    // Cột có tổng ở thanh tổng dưới lưới (Đơn giá không cộng dồn).
    private static readonly HashSet<string> SummableColumns = new()
    {
        nameof(SalesOrderReportLineItem.Quantity),       nameof(SalesOrderReportLineItem.PromotionQuantity),
        nameof(SalesOrderReportLineItem.SalesAmount),    nameof(SalesOrderReportLineItem.DiscountAmount),
        nameof(SalesOrderReportLineItem.ReturnQuantity), nameof(SalesOrderReportLineItem.ReturnValue),
        nameof(SalesOrderReportLineItem.PriceReductionValue),
    };

    private IReadOnlyList<ReportExportColumn> ExportColumns() =>
        ExportColumnsProvider?.Invoke() is { Count: > 0 } visible ? visible : FallbackExportColumns;

    private static object? ReadColumnValue(SalesOrderReportLineItem line, string path) =>
        typeof(SalesOrderReportLineItem).GetProperty(path)?.GetValue(line);

    private static decimal SumColumn(IEnumerable<SalesOrderReportLineItem> lines, string path) =>
        lines.Sum(l => Convert.ToDecimal(ReadColumnValue(l, path) ?? 0m));

    private static bool IsQuantityColumn(string path) =>
        path is nameof(SalesOrderReportLineItem.Quantity) or nameof(SalesOrderReportLineItem.PromotionQuantity)
             or nameof(SalesOrderReportLineItem.ReturnQuantity);

    private ClosedXML.Excel.XLWorkbook BuildWorkbook()
    {
        var columns = ExportColumns();
        var lastCol = columns.Count;

        var workbook  = new ClosedXML.Excel.XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Sổ chi tiết");
        worksheet.Style.Font.FontName = "Times New Roman";
        worksheet.Style.Font.FontSize = 11;

        var center    = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;
        var thin      = ClosedXML.Excel.XLBorderStyleValues.Thin;
        var gridColor = ClosedXML.Excel.XLColor.FromHtml("#A6A6A6");

        var titleRange = worksheet.Range(1, 1, 1, lastCol);
        titleRange.Merge();
        titleRange.Value = ReportTitle;
        titleRange.Style.Font.Bold     = true;
        titleRange.Style.Font.FontSize = 14;
        titleRange.Style.Alignment.Horizontal = center;

        var periodRange = worksheet.Range(2, 1, 2, lastCol);
        periodRange.Merge();
        periodRange.Value = Subtitle;
        periodRange.Style.Font.Bold = true;
        periodRange.Style.Alignment.Horizontal = center;

        const int headerRow = 3;
        for (var c = 0; c < lastCol; c++)
            worksheet.Cell(headerRow, c + 1).Value = columns[c].Header;
        var headerRange = worksheet.Range(headerRow, 1, headerRow, lastCol);
        headerRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#C5D9F1");
        headerRange.Style.Alignment.Horizontal = center;
        headerRange.Style.Font.Bold = true;

        void WriteCell(int r, int c, object? value, string path)
        {
            var cell = worksheet.Cell(r, c);
            switch (value)
            {
                case int i:
                    cell.Value = i;
                    cell.Style.NumberFormat.Format = "#,##0;[Red]-#,##0";
                    break;
                case decimal d:
                    cell.Value = IsQuantityColumn(path) ? (int)d : d;
                    cell.Style.NumberFormat.Format = "#,##0;[Red]-#,##0";
                    break;
                case DateTime dt:
                    cell.SetValue(dt.ToString("dd/MM/yyyy"));
                    break;
                default:
                    // Mã hàng/khách/SĐT là chữ (vd "0909…") — ghi dạng text để Excel không đổi thành số.
                    cell.SetValue(value?.ToString() ?? "");
                    break;
            }
        }

        var row = headerRow + 1;
        foreach (var line in Items)
        {
            for (var c = 0; c < lastCol; c++)
                WriteCell(row, c + 1, ReadColumnValue(line, columns[c].PropertyPath), columns[c].PropertyPath);
            row++;
        }

        var footerRow = row;
        worksheet.Cell(footerRow, 1).SetValue($"Số dòng = {Items.Count}");
        for (var c = 1; c < lastCol; c++)
        {
            var path = columns[c].PropertyPath;
            if (SummableColumns.Contains(path)) WriteCell(footerRow, c + 1, SumColumn(Items, path), path);
        }
        var footerRange = worksheet.Range(footerRow, 1, footerRow, lastCol);
        footerRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#F2F2F2");
        footerRange.Style.Font.Bold = true;

        var table = worksheet.Range(headerRow, 1, footerRow, lastCol);
        table.Style.Border.OutsideBorder      = thin;
        table.Style.Border.InsideBorder       = thin;
        table.Style.Border.OutsideBorderColor = gridColor;
        table.Style.Border.InsideBorderColor  = gridColor;

        worksheet.Columns(1, lastCol).AdjustToContents(headerRow, footerRow);
        worksheet.SheetView.FreezeRows(headerRow);
        return workbook;
    }

    private static string FormatPrintValue(object? value, string path) => value switch
    {
        DateTime dt => dt.ToString("dd/MM/yyyy"),
        int i       => i.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")),
        decimal d when IsQuantityColumn(path) => ((int)d).ToString("N0", CultureInfo.GetCultureInfo("vi-VN")),
        decimal d   => FormatMoney(d),
        _           => value?.ToString() ?? "",
    };

    private FlowDocument BuildReportDocument()
    {
        var doc = new FlowDocument
        {
            FontFamily  = new FontFamily("Segoe UI"),
            FontSize    = 10,
            PagePadding = new Thickness(20),
        };

        doc.Blocks.Add(new Paragraph(new Bold(new Run(ReportTitle)) { FontSize = 18 })
        {
            TextAlignment = TextAlignment.Center,
            Margin        = new Thickness(0, 0, 0, 4),
        });
        doc.Blocks.Add(new Paragraph(new Run(Subtitle))
        {
            TextAlignment = TextAlignment.Center,
            FontSize      = 12,
            Margin        = new Thickness(0, 0, 0, 12),
        });

        // Cột in = cột đang hiện; độ rộng chia theo tỉ lệ độ rộng cột trên lưới (Star) để vừa khổ giấy.
        var columns = ExportColumns();
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 4) };
        foreach (var column in columns)
            table.Columns.Add(new TableColumn { Width = new GridLength(column.Width > 0 ? column.Width : 100, GridUnitType.Star) });

        var rowGroup = new TableRowGroup();
        rowGroup.Rows.Add(HeaderRow(columns.Select(c => c.Header).ToArray()));

        foreach (var line in Items)
            rowGroup.Rows.Add(DataRow(columns.Select(c => FormatPrintValue(ReadColumnValue(line, c.PropertyPath), c.PropertyPath)).ToArray()));

        var totals = new TableRow { Background = Brushes.WhiteSmoke };
        for (var c = 0; c < columns.Count; c++)
        {
            var path = columns[c].PropertyPath;
            var text = c == 0 ? $"Số dòng = {Items.Count}"
                     : SummableColumns.Contains(path) ? FormatPrintValue(SumColumn(Items, path), path)
                     : "";
            totals.Cells.Add(BoldCell(text));
        }
        rowGroup.Rows.Add(totals);

        table.RowGroups.Add(rowGroup);
        doc.Blocks.Add(table);
        return doc;
    }

    private static TableCell BoldCell(string text, int columnSpan = 1)
        => new(new Paragraph(new Bold(new Run(text))) { TextAlignment = TextAlignment.Center })
        {
            Padding         = new Thickness(3),
            BorderBrush     = Brushes.Black,
            BorderThickness = new Thickness(0.5),
            ColumnSpan      = columnSpan,
        };

    private static TableRow HeaderRow(params string[] headers)
    {
        var row = new TableRow { Background = Brushes.WhiteSmoke };
        foreach (var h in headers)
        {
            row.Cells.Add(new TableCell(new Paragraph(new Bold(new Run(h))) { TextAlignment = TextAlignment.Center })
            {
                Padding         = new Thickness(3),
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
            });
        }
        return row;
    }

    private static TableRow DataRow(params string[] values)
    {
        var row = new TableRow();
        foreach (var v in values)
        {
            row.Cells.Add(new TableCell(new Paragraph(new Run(v)) { TextAlignment = TextAlignment.Center })
            {
                Padding         = new Thickness(3),
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
            });
        }
        return row;
    }

    private static string FormatMoney(decimal value) => MoneyFormat.Format(value);
}
