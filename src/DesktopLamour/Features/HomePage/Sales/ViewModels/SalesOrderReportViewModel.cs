// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopLamour.Core.Navigation;
using DesktopLamour.Core.ViewModels;
using DesktopLamour.Features.HomePage.Sales.Domain.Models;
using DesktopLamour.Features.HomePage.Sales.Domain.UseCases;
using DesktopLamour.Features.HomePage.Sales.Views;
using DesktopLamour.Shared.Helpers;
using DesktopLamour.Shared.Models;
using Microsoft.Win32;

namespace DesktopLamour.Features.HomePage.Sales.ViewModels;

public partial class SalesOrderReportViewModel : ViewModelBase, INavigationParameterAware
{
    private readonly IGetSalesOrderSummaryReportUseCase _getSummaryReport;
    private readonly INavigationService                 _navigationService;
    private readonly Func<SalesOrderReportFilterWindow>  _reportFilterWindowFactory;

    [ObservableProperty] private bool                    _isLoading;
    [ObservableProperty] private bool                    _hasError;
    [ObservableProperty] private string                  _errorMessage = string.Empty;
    [ObservableProperty] private bool                    _hasLines;
    [ObservableProperty] private SalesOrderReportFilter?  _currentFilter;

    [ObservableProperty] private int     _rowCount;
    [ObservableProperty] private int     _totalQuantitySold;
    [ObservableProperty] private decimal _totalSalesAmount;
    [ObservableProperty] private decimal _totalDiscountAmount;
    [ObservableProperty] private int     _totalReturnQuantity;
    [ObservableProperty] private decimal _totalReturnValue;
    [ObservableProperty] private decimal _totalDiscountValue;
    [ObservableProperty] private decimal _totalNetRevenue;
    [ObservableProperty] private decimal _totalCostAmount;
    [ObservableProperty] private decimal _totalGrossProfit;
    [ObservableProperty] private int     _totalPromotionQuantity;

    // 2026-12-31: cột tuỳ chọn SĐT / Địa chỉ / Số lượng KM — "Available" = report này CÓ cột đó
    // (theo dimension tham gia); còn hiện hay ẩn do người dùng tích ở menu chuột phải tiêu đề cột
    // (mặc định ẩn, xem SalesOrderReportView + ReportColumnPreferences).
    [ObservableProperty] private bool _isPhoneColumnAvailable;
    [ObservableProperty] private bool _isAddressColumnAvailable;
    [ObservableProperty] private bool _isPromotionColumnAvailable;

    [ObservableProperty] private bool _isUnitColumnVisible;

    // "Tên nhóm KH" chỉ có ý nghĩa khi report gồm dimension Khách hàng — ẩn hẳn ở các report
    // không liên quan tới khách hàng (vd. "Mặt hàng" đơn thuần) thay vì hiện cột luôn rỗng.
    [ObservableProperty] private bool _isCustomerGroupColumnVisible;

    // 2026-09-18: sau khi xem đủ ảnh mẫu cho 4/10 report type, xác nhận: KHÔNG có rule chung nào
    // suy ra được hiện/ẩn cột từ dimension tham gia — mỗi report type của MISA có bộ cột RIÊNG.
    // Thay ForEach-derive-từ-cờ bằng 1 bảng cấu hình tường minh theo từng report type (ColumnConfigs
    // bên dưới) — nơi DUY NHẤT cần sửa khi có thêm ảnh mẫu mới xác nhận sai/thiếu.
    [ObservableProperty] private bool _isProfitColumnsVisible;

    // "Tỉnh/Thành phố · Quận/Huyện · Xã/Phường" — chỉ xác nhận có ở report "Khách hàng" đơn thuần.
    [ObservableProperty] private bool _isCustomerAddressColumnsVisible;

    // Cột "Mã hàng"/"Tên hàng" trong XAML là header tĩnh nhưng dữ liệu thực chất là danh tính của
    // dimension TRONG (inner) của report type đang chọn — trước đây luôn hard-code "Mã hàng"/"Tên
    // hàng" dù đang hiển thị Mã/Tên nhân viên hoặc khách hàng. 2 property này được code-behind
    // (SalesOrderReportView.xaml.cs) gán trực tiếp vào Header của 2 cột đó mỗi khi đổi report type.
    [ObservableProperty] private string _innerCodeLabel = "Mã hàng";
    [ObservableProperty] private string _innerNameLabel = "Tên hàng";

    // Report 2 chiều hiện dạng bảng phẳng kiểu MISA — dimension NGOÀI (vd. Nhân viên trong "Nhân
    // viên & khách hàng") cũng là 2 cột thật trên MỌI dòng, không co gọn theo Expander/group-header
    // nữa. Rỗng + ẩn cột khi report chỉ có 1 dimension.
    [ObservableProperty] private string _outerCodeLabel = "";
    [ObservableProperty] private string _outerNameLabel = "";
    [ObservableProperty] private bool   _isOuterColumnVisible;

    // 2026-09-18: dimension GIỮA cho report 3 chiều cố định "Nhân viên, khách hàng và mặt hàng" —
    // chỉ true cho đúng report này (xem ReportDisplayRow.MiddleName/SetMiddleId).
    [ObservableProperty] private bool   _isMiddleColumnVisible;

    // ── Filter theo từng cột — nhúng ngay trong header lưới (khớp UI MISA), cùng pattern đã dùng
    // ở SalesOrderReportDetailView/WarehouseTransactionListView: cột text dùng Contains-match string,
    // cột số dùng NumericColumnFilter (operator =, ≤, ≥... + giá trị). AND tất cả với nhau.
    [ObservableProperty] private string _filterOuterCode         = string.Empty;
    [ObservableProperty] private string _filterOuterName         = string.Empty;
    [ObservableProperty] private string _filterInnerCode         = string.Empty;
    [ObservableProperty] private string _filterInnerName         = string.Empty;
    [ObservableProperty] private string _filterUnit              = string.Empty;
    [ObservableProperty] private string _filterCustomerGroupName = string.Empty;
    [ObservableProperty] private string _filterMiddleName          = string.Empty;
    [ObservableProperty] private string _filterCustomerProvince    = string.Empty;
    [ObservableProperty] private string _filterCustomerDistrict    = string.Empty;
    [ObservableProperty] private string _filterCustomerWard        = string.Empty;
    [ObservableProperty] private string _filterPhone               = string.Empty;
    [ObservableProperty] private string _filterAddress             = string.Empty;

    partial void OnFilterOuterCodeChanged(string value)         => RowsView.Refresh();
    partial void OnFilterOuterNameChanged(string value)         => RowsView.Refresh();
    partial void OnFilterInnerCodeChanged(string value)         => RowsView.Refresh();
    partial void OnFilterInnerNameChanged(string value)         => RowsView.Refresh();
    partial void OnFilterUnitChanged(string value)              => RowsView.Refresh();
    partial void OnFilterCustomerGroupNameChanged(string value) => RowsView.Refresh();
    partial void OnFilterMiddleNameChanged(string value)          => RowsView.Refresh();
    partial void OnFilterCustomerProvinceChanged(string value)    => RowsView.Refresh();
    partial void OnFilterCustomerDistrictChanged(string value)    => RowsView.Refresh();
    partial void OnFilterCustomerWardChanged(string value)        => RowsView.Refresh();
    partial void OnFilterPhoneChanged(string value)               => RowsView.Refresh();
    partial void OnFilterAddressChanged(string value)             => RowsView.Refresh();

    public NumericColumnFilter QuantitySoldFilter    { get; } = new();
    public NumericColumnFilter SalesAmountFilter     { get; } = new();
    public NumericColumnFilter DiscountAmountFilter  { get; } = new();
    public NumericColumnFilter ReturnQuantityFilter  { get; } = new();
    public NumericColumnFilter ReturnValueFilter     { get; } = new();
    public NumericColumnFilter DiscountValueFilter   { get; } = new();
    public NumericColumnFilter NetRevenueFilter      { get; } = new();
    public NumericColumnFilter CostAmountFilter      { get; } = new();
    public NumericColumnFilter GrossProfitFilter     { get; } = new();
    public NumericColumnFilter GrossProfitRateFilter { get; } = new();
    public NumericColumnFilter PromotionQuantityFilter { get; } = new();

    private bool MatchesAllFilters(object obj)
    {
        if (obj is not ReportDisplayRow row) return false;

        return Matches(FilterOuterCode, row.OuterCode)
            && Matches(FilterOuterName, row.OuterName)
            && Matches(FilterInnerCode, row.ProductCode)
            && Matches(FilterInnerName, row.ProductName)
            && Matches(FilterUnit, row.Unit)
            && QuantitySoldFilter.Matches(row.QuantitySold)
            && SalesAmountFilter.Matches(row.SalesAmount)
            && DiscountAmountFilter.Matches(row.DiscountAmount)
            && ReturnQuantityFilter.Matches(row.ReturnQuantity)
            && ReturnValueFilter.Matches(row.ReturnValue)
            && DiscountValueFilter.Matches(row.DiscountValue)
            && NetRevenueFilter.Matches(row.NetRevenue)
            && CostAmountFilter.Matches(row.CostAmount)
            && GrossProfitFilter.Matches(row.GrossProfit)
            && GrossProfitRateFilter.Matches(row.GrossProfitRate)
            && Matches(FilterCustomerGroupName, row.CustomerGroupName)
            && Matches(FilterMiddleName, row.MiddleName)
            && Matches(FilterCustomerProvince, row.CustomerProvince)
            && Matches(FilterCustomerDistrict, row.CustomerDistrict)
            && Matches(FilterCustomerWard, row.CustomerWard)
            && Matches(FilterPhone, row.Phone)
            && Matches(FilterAddress, row.Address)
            && PromotionQuantityFilter.Matches(row.PromotionQuantity);
    }

    private static bool Matches(string filter, string cellText)
        => string.IsNullOrWhiteSpace(filter)
        || (!string.IsNullOrEmpty(cellText) && cellText.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase));

    public ObservableCollection<SalesOrderSummaryLineItem> Items { get; } = new();

    private List<ReportDisplayRow> _displayRows = new();

    [ObservableProperty]
    private ICollectionView _rowsView = CollectionViewSource.GetDefaultView(new List<ReportDisplayRow>());

    // 2026-09-18: "&" → "và" chỉ trong tiêu đề hiển thị (khớp ảnh mẫu MISA "... THEO NHÂN VIÊN VÀ
    // KHÁCH HÀNG") — KHÔNG đổi hằng số SalesOrderReportTypes (vẫn dùng "&" làm key/label dropdown ở
    // nơi khác, tránh phá vỡ GroupingsByType/SalesOrderReportFilterWindow).
    public string ReportTitle =>
        $"TỔNG HỢP BÁN HÀNG THEO {(CurrentFilter?.ReportType ?? SalesOrderReportTypes.ByProduct).Replace("&", "và").ToUpperInvariant()}";

    partial void OnCurrentFilterChanged(SalesOrderReportFilter? value) => OnPropertyChanged(nameof(ReportTitle));

    private static readonly Dictionary<string, (SummaryDimension Field, Func<SalesOrderSummaryLineItem, string> Key, string Label)[]> GroupingsByType = new()
    {
        [SalesOrderReportTypes.ByProduct] =
            new[] { (Field: SummaryDimension.Product, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.ProductName), Label: "Mặt hàng") },
        [SalesOrderReportTypes.ByProductThenCustomer] =
            new[]
            {
                (Field: SummaryDimension.Product,  Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.ProductName),  Label: "Mặt hàng"),
                (Field: SummaryDimension.Customer, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.CustomerName), Label: "Khách hàng"),
            },
        [SalesOrderReportTypes.ByProductThenEmployee] =
            new[]
            {
                (Field: SummaryDimension.Product,  Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.ProductName),  Label: "Mặt hàng"),
                (Field: SummaryDimension.Employee, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.EmployeeName), Label: "Nhân viên"),
            },
        [SalesOrderReportTypes.ByCustomer] =
            new[] { (Field: SummaryDimension.Customer, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.CustomerName), Label: "Khách hàng") },
        [SalesOrderReportTypes.ByEmployee] =
            new[] { (Field: SummaryDimension.Employee, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.EmployeeName), Label: "Nhân viên") },
        [SalesOrderReportTypes.ByEmployeeThenCustomer] =
            new[]
            {
                (Field: SummaryDimension.Employee, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.EmployeeName), Label: "Nhân viên"),
                (Field: SummaryDimension.Customer, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.CustomerName), Label: "Khách hàng"),
            },
        [SalesOrderReportTypes.ByEmployeeUnit] =
            new[] { (Field: SummaryDimension.EmployeeUnit, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.EmployeeUnit ?? ""), Label: "Đơn vị") },
        // 3 CHIỀU cố định: Nhân viên (ngoài, gom nhóm) > Khách hàng (giữa, cột phẳng) > Mặt hàng
        // (trong, dùng chung cột Mã hàng/Tên hàng sẵn có — xem innerField trong RebuildDisplayRows).
        [SalesOrderReportTypes.ByEmployeeCustomerProduct] =
            new[]
            {
                (Field: SummaryDimension.Employee, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.EmployeeName), Label: "Nhân viên"),
                (Field: SummaryDimension.Customer, Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.CustomerName), Label: "Khách hàng"),
                (Field: SummaryDimension.Product,  Key: (Func<SalesOrderSummaryLineItem, string>)(i => i.ProductName),  Label: "Mặt hàng"),
            },
    };

    // 2026-09-18: bảng cấu hình cột riêng cho TỪNG report type — thay cho việc suy hiện/ẩn cột từ
    // dimension tham gia (đã chứng minh SAI qua nhiều ảnh mẫu MISA thật). Dòng có "confirmed" là đã
    // xác nhận qua ảnh chụp thật; dòng "default" là suy đoán bảo thủ (ẩn hết những gì chưa chắc) vì
    // MISA chưa từng cho xem ảnh của report đó — SỬA LẠI NGAY khi có ảnh mẫu xác nhận sai.
    private readonly record struct ReportColumnConfig(
        bool ShowUnitColumns,       // ĐVT / Số lượng bán / Số lượng trả lại
        bool ShowProfitColumns,     // Tiền vốn / Lãi gộp / Tỷ lệ lãi gộp (%)
        bool ShowCustomerGroup,     // Mã/Tên nhóm khách hàng
        bool ShowCustomerAddress,   // Tỉnh/Thành phố · Quận/Huyện · Xã/Phường
        bool IsGrouped);            // DataGrid.GroupStyle (Expander thu gọn)

    private static readonly Dictionary<string, ReportColumnConfig> ColumnConfigs = new()
    {
        [SalesOrderReportTypes.ByProduct]                 = new(true,  false, false, false, false), // confirmed
        [SalesOrderReportTypes.ByProductThenCustomer]      = new(true,  false, false, false, true),  // grouped confirmed; profit=false suy theo ByProductThenEmployee (chưa có ảnh riêng)
        [SalesOrderReportTypes.ByProductThenEmployee]      = new(true,  false, false, false, true),  // confirmed
        [SalesOrderReportTypes.ByCustomer]                 = new(false, false, false, true,  false), // confirmed
        [SalesOrderReportTypes.ByEmployee]                 = new(false, false, false, false, false), // confirmed
        [SalesOrderReportTypes.ByEmployeeThenCustomer]     = new(false, true,  true,  false, false), // confirmed
        [SalesOrderReportTypes.ByEmployeeUnit]             = new(false, false, false, false, false), // confirmed
        [SalesOrderReportTypes.ByEmployeeCustomerProduct]  = new(true,  false, false, false, true),  // confirmed
    };

    public SalesOrderReportViewModel(
        IGetSalesOrderSummaryReportUseCase getSummaryReport,
        INavigationService                 navigationService,
        Func<SalesOrderReportFilterWindow>  reportFilterWindowFactory)
    {
        _getSummaryReport          = getSummaryReport;
        _navigationService         = navigationService;
        _reportFilterWindowFactory = reportFilterWindowFactory;

        QuantitySoldFilter.Changed    = () => RowsView.Refresh();
        SalesAmountFilter.Changed     = () => RowsView.Refresh();
        DiscountAmountFilter.Changed  = () => RowsView.Refresh();
        ReturnQuantityFilter.Changed  = () => RowsView.Refresh();
        ReturnValueFilter.Changed     = () => RowsView.Refresh();
        DiscountValueFilter.Changed   = () => RowsView.Refresh();
        NetRevenueFilter.Changed      = () => RowsView.Refresh();
        CostAmountFilter.Changed      = () => RowsView.Refresh();
        GrossProfitFilter.Changed     = () => RowsView.Refresh();
        GrossProfitRateFilter.Changed = () => RowsView.Refresh();
        PromotionQuantityFilter.Changed = () => RowsView.Refresh();
    }

    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is not SalesOrderReportFilter filter) return;
        CurrentFilter = filter;
        _ = LoadAsync();
    }

    private async Task LoadAsync(CancellationToken ct = default)
    {
        IsLoading    = true;
        HasError     = false;
        ErrorMessage = string.Empty;
        try
        {
            var filter = CurrentFilter;
            var items = await _getSummaryReport.ExecuteAsync(
                filter?.ProductIds,
                filter?.EmployeeId,
                filter?.CustomerId,
                filter?.Unit,
                filter?.Category,
                filter?.FromDate,
                filter?.ToDate,
                ct);

            Items.Clear();
            foreach (var dto in items)
                Items.Add(SalesOrderSummaryLineItem.FromDto(dto));

            HasLines = Items.Count > 0;
            // Tổng footer (TotalSalesAmount...) giờ tính lại trong RebuildDisplayRows/
            // UpdateFilteredTotals — theo đúng tập dòng ĐANG HIỂN THỊ sau lọc, không phải toàn bộ
            // Items như RecalculateTotals() cũ.
            RebuildDisplayRows();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = $"Không thể tải dữ liệu: {ex.Message}";
        }
        finally { IsLoading = false; }
    }

    private static string ColumnLabelFor(SummaryDimension d) => d switch
    {
        SummaryDimension.Product      => "Tên hàng",
        SummaryDimension.Customer     => "Khách hàng",
        SummaryDimension.Employee     => "Nhân viên",
        SummaryDimension.EmployeeUnit => "Đơn vị",
        _ => "",
    };

    private static (string Code, string Name) CodeNameLabelFor(SummaryDimension d) => d switch
    {
        SummaryDimension.Product      => ("Mã hàng", "Tên hàng"),
        SummaryDimension.Customer     => ("Mã khách hàng", "Tên khách hàng"),
        SummaryDimension.Employee     => ("Mã nhân viên", "Tên nhân viên"),
        // EmployeeUnit: MISA không có mã đơn vị riêng — cột "Mã đơn vị" vẫn hiện chính tên Unit
        // (xem ReportDisplayRow.CodeNameFor).
        SummaryDimension.EmployeeUnit => ("Mã đơn vị", "Tên đơn vị"),
        _ => ("Mã", "Tên"),
    };

    private void RebuildDisplayRows()
    {
        var reportType = CurrentFilter?.ReportType ?? SalesOrderReportTypes.ByProduct;
        if (!GroupingsByType.TryGetValue(reportType, out var dimensions))
            dimensions = GroupingsByType[SalesOrderReportTypes.ByProduct];

        var config = ColumnConfigs.TryGetValue(reportType, out var cfg)
            ? cfg
            : new ReportColumnConfig(false, false, false, false, false); // report lạ chưa khai báo — ẩn hết cho an toàn

        // Leaf rows are grouped by ALL active dimensions combined (3 dims → one row per triple,
        // 2 dims → one row per pair, 1 dim → one row per value) — every row shown is a full
        // aggregate, never a raw line.
        var leafGroups = dimensions.Length switch
        {
            1 => Items.GroupBy(dimensions[0].Key),
            2 => Items.GroupBy(i => dimensions[0].Key(i) + "␟" + dimensions[1].Key(i)),
            _ => Items.GroupBy(i => dimensions[0].Key(i) + "␟" + dimensions[1].Key(i) + "␟" + dimensions[2].Key(i)),
        };

        var hasOuter    = dimensions.Length >= 2; // có dimension NGOÀI (group/flat) từ 2 chiều trở lên
        var is3D        = dimensions.Length == 3;
        var innerField  = dimensions[^1].Field;

        IsUnitColumnVisible          = config.ShowUnitColumns;
        IsCustomerGroupColumnVisible = config.ShowCustomerGroup;
        IsCustomerAddressColumnsVisible = config.ShowCustomerAddress;
        IsProfitColumnsVisible       = config.ShowProfitColumns;
        IsMiddleColumnVisible        = is3D;

        // SĐT/Địa chỉ theo Khách hàng nếu report có dimension Khách hàng; không thì SĐT Nhân viên
        // (nhân viên không có địa chỉ). Số lượng KM đi cùng nhóm cột hàng hoá (ĐVT/SL bán).
        SummaryDimension? contactField =
            dimensions.Any(d => d.Field == SummaryDimension.Customer) ? SummaryDimension.Customer
            : dimensions.Any(d => d.Field == SummaryDimension.Employee) ? SummaryDimension.Employee
            : null;
        IsPhoneColumnAvailable     = contactField is not null;
        IsAddressColumnAvailable   = contactField == SummaryDimension.Customer;
        IsPromotionColumnAvailable = config.ShowUnitColumns;
        (InnerCodeLabel, InnerNameLabel) = CodeNameLabelFor(innerField);

        // Dimension NGOÀI hiện dạng cột phẳng (Mã/Tên) CHỈ khi có outer VÀ report đó không gom
        // nhóm (report gom nhóm đã hiện danh tính ngoài trong header Expander rồi — xem
        // GroupDescriptions bên dưới, cùng dùng config.IsGrouped để tránh 2 nguồn sự thật).
        IsOuterColumnVisible = hasOuter && !config.IsGrouped;
        (OuterCodeLabel, OuterNameLabel) = hasOuter ? CodeNameLabelFor(dimensions[0].Field) : ("", "");

        var rows = new List<ReportDisplayRow>();
        foreach (var group in leafGroups)
        {
            var groupItems = group.ToList();
            var row = ReportDisplayRow.Aggregate(groupItems, innerField, config.ShowUnitColumns);
            if (hasOuter)
            {
                row.GroupKey   = dimensions[0].Key(groupItems[0]);
                row.GroupLabel = ColumnLabelFor(dimensions[0].Field);
                row.SetOuterId(dimensions[0].Field, groupItems[0]);
            }
            if (is3D)
                row.SetMiddleId(dimensions[1].Field, groupItems[0]);
            row.SetContact(contactField, groupItems[0]);
            rows.Add(row);
        }

        // Aggregate() always writes the row's own identity into ProductName, regardless of which
        // dimension it actually represents — so sorting by ProductName works uniformly here.
        IOrderedEnumerable<ReportDisplayRow> ordered = hasOuter
            ? rows.OrderBy(r => r.GroupKey, StringComparer.CurrentCultureIgnoreCase)
            : rows.OrderBy(r => r.ProductName, StringComparer.CurrentCultureIgnoreCase);
        if (hasOuter && is3D)
            ordered = ordered.ThenBy(r => r.MiddleName, StringComparer.CurrentCultureIgnoreCase);
        if (hasOuter)
            ordered = ordered.ThenBy(r => r.ProductName, StringComparer.CurrentCultureIgnoreCase);

        _displayRows = ordered.ToList();

        // 2026-09-18 (theo yêu cầu, khớp ảnh mẫu MISA cây gom nhóm có thể thu gọn): GroupDescriptions
        // CHỈ thêm cho report có config.IsGrouped=true ("Mặt hàng & khách hàng", "Mặt hàng & nhân
        // viên", report 3 chiều) — DataGrid.GroupStyle (xem SalesOrderReportView.xaml) tự render mỗi
        // group thành 1 Expander thu gọn được. Các report 2 chiều KHÁC vẫn giữ bảng phẳng như thiết
        // kế gốc (ảnh mẫu MISA "Nhân viên & khách hàng" xác nhận KHÔNG gom nhóm mặc định — gom nhóm ở
        // MISA thực chất là tính năng kéo-thả cột tương tác, không cố định theo report type; các
        // report có IsGrouped=true ở đây là trường hợp riêng được xác nhận qua ảnh/yêu cầu làm cứng).
        var view = new ListCollectionView(_displayRows);
        if (hasOuter)
        {
            if (config.IsGrouped)
                view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ReportDisplayRow.GroupKey)));
            view.SortDescriptions.Add(new SortDescription(nameof(ReportDisplayRow.GroupKey), ListSortDirection.Ascending));
            if (is3D)
                view.SortDescriptions.Add(new SortDescription(nameof(ReportDisplayRow.MiddleName), ListSortDirection.Ascending));
            view.SortDescriptions.Add(new SortDescription(nameof(ReportDisplayRow.ProductName), ListSortDirection.Ascending));
        }
        else
        {
            view.SortDescriptions.Add(new SortDescription(nameof(ReportDisplayRow.ProductName), ListSortDirection.Ascending));
        }

        // Filter theo cột (MatchesAllFilters) áp ngay khi gán — RowCount/tổng footer phải đếm
        // đúng số dòng ĐANG HIỂN THỊ sau lọc, không phải toàn bộ _displayRows. CollectionChanged
        // tự bắn Reset sau mỗi Refresh() nên chỉ cần gắn 1 lần cho view mới này.
        view.Filter = MatchesAllFilters;
        // CollectionChanged là explicit interface implementation của ICollectionView trên
        // CollectionView (không public qua kiểu cụ thể ListCollectionView) — phải ép kiểu về
        // ICollectionView mới gắn handler được, khớp cách CustomerListViewModel đã làm.
        ((ICollectionView)view).CollectionChanged += (_, _) => UpdateFilteredTotals(view);

        RowsView = view;
        UpdateFilteredTotals(view);
    }

    private void UpdateFilteredTotals(ICollectionView view)
    {
        var rows = view.Cast<ReportDisplayRow>().ToList();
        RowCount            = rows.Count;
        TotalQuantitySold   = rows.Sum(r => r.QuantitySold);
        TotalSalesAmount    = rows.Sum(r => r.SalesAmount);
        TotalDiscountAmount = rows.Sum(r => r.DiscountAmount);
        TotalReturnQuantity = rows.Sum(r => r.ReturnQuantity);
        TotalReturnValue    = rows.Sum(r => r.ReturnValue);
        TotalDiscountValue  = rows.Sum(r => r.DiscountValue);
        TotalNetRevenue     = rows.Sum(r => r.NetRevenue);
        TotalCostAmount     = rows.Sum(r => r.CostAmount);
        TotalGrossProfit    = rows.Sum(r => r.GrossProfit);
        TotalPromotionQuantity = rows.Sum(r => r.PromotionQuantity);
    }

    private List<ReportDisplayRow> BuildExportRows()
    {
        var result = new List<ReportDisplayRow>();
        string? lastKey = null;
        foreach (var row in _displayRows)
        {
            if (row.GroupKey is not null && row.GroupKey != lastKey)
            {
                var groupRows = _displayRows.Where(r => r.GroupKey == row.GroupKey).ToList();
                result.Add(new ReportDisplayRow
                {
                    IsGroupHeader  = true,
                    ProductName    = $"{row.GroupLabel} : {row.GroupKey} ({groupRows.Count})",
                    QuantitySold   = groupRows.Sum(r => r.QuantitySold),
                    SalesAmount    = groupRows.Sum(r => r.SalesAmount),
                    DiscountAmount = groupRows.Sum(r => r.DiscountAmount),
                    ReturnQuantity = groupRows.Sum(r => r.ReturnQuantity),
                    ReturnValue    = groupRows.Sum(r => r.ReturnValue),
                    NetRevenue     = groupRows.Sum(r => r.NetRevenue),
                });
                lastKey = row.GroupKey;
            }
            result.Add(row);
        }
        return result;
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    [RelayCommand]
    private void DismissError() => HasError = false;

    [RelayCommand]
    private void ChooseParameters()
    {
        var window = _reportFilterWindowFactory();
        if (window.ShowDialog() == true)
        {
            CurrentFilter = window.BuildFilter();
            _ = LoadAsync();
        }
    }

    // Double-click a summary row → drill down into the raw transactions behind it,
    // narrowed to whichever dimension(s) that row represents (product/customer/employee).
    [RelayCommand]
    private void DrillDown(ReportDisplayRow? row)
    {
        if (row is null) return;

        var reportType = CurrentFilter?.ReportType ?? SalesOrderReportTypes.ByProduct;
        if (!GroupingsByType.TryGetValue(reportType, out var dimensions))
            dimensions = GroupingsByType[SalesOrderReportTypes.ByProduct];

        // 2026-09-18: "—" → "; " khớp mẫu MISA ("Mặt hàng: X; Khách hàng: Y; Từ ngày...") — Subtitle
        // ở SalesOrderReportDetailViewModel nối tiếp Title này với FilterSummary bằng "; " nên cả
        // 2 dấu ngăn cách giờ đồng nhất.
        var innerLabel = ColumnLabelFor(dimensions[^1].Field);
        var title = row.GroupLabel is not null
            ? $"{row.GroupLabel}: {row.GroupKey}; {innerLabel}: {row.ProductName}"
            : $"{innerLabel}: {row.ProductName}";
        // 2026-09-18: report 3 chiều cố định — nối thêm dimension GIỮA (Khách hàng) vào cuối, khớp
        // đúng thứ tự quan sát được trong ảnh mẫu MISA ("Nhân viên: X; Mặt hàng: Y; Khách hàng: Z" —
        // outer;inner;middle, không phải outer;middle;inner).
        if (dimensions.Length == 3)
        {
            var middleLabel = ColumnLabelFor(dimensions[1].Field);
            title += $"; {middleLabel}: {row.MiddleName}";
        }

        var filter = CurrentFilter;
        var detailFilter = new SalesOrderDetailFilter
        {
            Title            = title,
            ProductId        = row.ProductId,
            CustomerId       = row.CustomerId,
            EmployeeId       = row.EmployeeId,
            Unit             = filter?.Unit,
            Category         = filter?.Category,
            FromDate         = filter?.FromDate,
            ToDate           = filter?.ToDate,
            SourceReportType = reportType,
        };

        _navigationService.NavigateTo(NavigationRoutes.SalesOrders.ReportDetail, detailFilter);
    }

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
        printDialog.PrintDocument(paginatorSource.DocumentPaginator, "Báo cáo bán hàng");
    }

    [RelayCommand]
    private void ExportExcel()
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Filter   = "Excel Files|*.xlsx",
                FileName = $"{ToExcelFileName(ReportTitle)}.xlsx",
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
            var path = ReportSharingHelper.SaveWorkbookToTempFile(workbook, "TongHopBanHang");
            ReportSharingHelper.RevealInExplorer(path);
            ReportSharingHelper.OpenMailClient(
                ReportTitle,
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
            var path = ReportSharingHelper.SaveWorkbookToTempFile(workbook, "TongHopBanHang");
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

    // 2026-12-30: file Excel khớp màn hình + mẫu MISA "TONG_HOP_BAN_HANG_THEO_MAT_HANG.xlsx":
    // dòng 1 tiêu đề (gộp ô, đậm, cỡ 14), dòng 2 kỳ báo cáo, dòng 3 tiêu đề cột nền xanh, dữ liệu
    // đúng các cột ĐANG HIỆN (View cấp qua ExportColumnsProvider, theo DisplayIndex) và đúng các dòng
    // ĐANG HIỆN sau lọc/sắp xếp (RowsView), dòng cuối "Số dòng = N" + tổng giống thanh tổng dưới lưới.
    public Func<IReadOnlyList<ReportExportColumn>>? ExportColumnsProvider { get; set; }

    private static readonly ReportExportColumn[] FallbackExportColumns =
    {
        new("Mã hàng", nameof(ReportDisplayRow.ProductCode)),
        new("Tên hàng", nameof(ReportDisplayRow.ProductName)),
        new("ĐVT", nameof(ReportDisplayRow.Unit)),
        new("Số lượng bán", nameof(ReportDisplayRow.QuantitySold)),
        new("Doanh số bán", nameof(ReportDisplayRow.SalesAmount)),
        new("Chiết khấu", nameof(ReportDisplayRow.DiscountAmount)),
        new("Số lượng trả lại", nameof(ReportDisplayRow.ReturnQuantity)),
        new("Giá trị trả lại", nameof(ReportDisplayRow.ReturnValue)),
        new("Giá trị giảm giá", nameof(ReportDisplayRow.DiscountValue)),
        new("Doanh thu thuần", nameof(ReportDisplayRow.NetRevenue)),
    };

    // Cột có tổng ở thanh tổng dưới lưới (Tỷ lệ lãi gộp không cộng dồn được → không có tổng).
    private static readonly HashSet<string> SummableColumns = new()
    {
        nameof(ReportDisplayRow.QuantitySold),   nameof(ReportDisplayRow.SalesAmount),
        nameof(ReportDisplayRow.DiscountAmount), nameof(ReportDisplayRow.ReturnQuantity),
        nameof(ReportDisplayRow.ReturnValue),    nameof(ReportDisplayRow.DiscountValue),
        nameof(ReportDisplayRow.NetRevenue),     nameof(ReportDisplayRow.CostAmount),
        nameof(ReportDisplayRow.GrossProfit),    nameof(ReportDisplayRow.PromotionQuantity),
    };

    // Mẫu MISA: 1 ngày → "Ngày 30 tháng 12 năm 2026"; nhiều ngày → "Từ ngày 01/12/2026 đến ngày 30/12/2026".
    internal static string ExcelPeriodLine(DateTime? from, DateTime? to)
    {
        if (!from.HasValue || !to.HasValue) return "Tất cả chứng từ";
        return from.Value.Date == to.Value.Date
            ? $"Ngày {from.Value:dd} tháng {from.Value:MM} năm {from.Value:yyyy}"
            : $"Từ ngày {from.Value:dd/MM/yyyy} đến ngày {to.Value:dd/MM/yyyy}";
    }

    // "TỔNG HỢP BÁN HÀNG THEO MẶT HÀNG" → "TONG_HOP_BAN_HANG_THEO_MAT_HANG" (giống tên file MISA).
    internal static string ToExcelFileName(string title)
    {
        var decomposed = title.Replace('Đ', 'D').Replace('đ', 'd').Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        }
        var name = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "_+", "_").Trim('_');
        return string.IsNullOrEmpty(name) ? "TONG_HOP_BAN_HANG" : name;
    }

    private static object? ReadColumnValue(ReportDisplayRow row, string path) =>
        typeof(ReportDisplayRow).GetProperty(path)?.GetValue(row);

    private ClosedXML.Excel.XLWorkbook BuildWorkbook()
    {
        var columns = ExportColumnsProvider?.Invoke() is { Count: > 0 } visible
            ? visible
            : FallbackExportColumns;
        var lastCol = columns.Count;

        var workbook  = new ClosedXML.Excel.XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Báo cáo");
        worksheet.Style.Font.FontName = "Times New Roman";
        worksheet.Style.Font.FontSize = 11;

        var center = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;
        var thin   = ClosedXML.Excel.XLBorderStyleValues.Thin;
        var gridColor = ClosedXML.Excel.XLColor.FromHtml("#A6A6A6");

        // Dòng 1–2: tiêu đề + kỳ báo cáo, gộp ngang hết số cột đang xuất.
        var titleRange = worksheet.Range(1, 1, 1, lastCol);
        titleRange.Merge();
        titleRange.Value = ReportTitle;
        titleRange.Style.Font.Bold     = true;
        titleRange.Style.Font.FontSize = 14;
        titleRange.Style.Alignment.Horizontal = center;

        var periodRange = worksheet.Range(2, 1, 2, lastCol);
        periodRange.Merge();
        periodRange.Value = ExcelPeriodLine(CurrentFilter?.FromDate, CurrentFilter?.ToDate);
        periodRange.Style.Font.Bold = true;
        periodRange.Style.Alignment.Horizontal = center;

        // Dòng 3: tiêu đề cột.
        const int headerRow = 3;
        for (var c = 0; c < lastCol; c++)
            worksheet.Cell(headerRow, c + 1).Value = columns[c].Header;
        var headerRange = worksheet.Range(headerRow, 1, headerRow, lastCol);
        headerRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#C5D9F1");
        headerRange.Style.Alignment.Horizontal = center;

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
                    cell.Value = d;
                    cell.Style.NumberFormat.Format = path == nameof(ReportDisplayRow.GrossProfitRate)
                        ? "#,##0.00;[Red]-#,##0.00"
                        : "#,##0;[Red]-#,##0";
                    break;
                default:
                    // Mã hàng/khách là chữ (vd "01") — ghi dạng text để Excel không đổi thành số.
                    cell.SetValue(value?.ToString() ?? "");
                    break;
            }
        }

        var row = headerRow + 1;
        var exportedRows = new List<ReportDisplayRow>();

        void WriteDataRow(ReportDisplayRow line)
        {
            for (var c = 0; c < lastCol; c++)
                WriteCell(row, c + 1, ReadColumnValue(line, columns[c].PropertyPath), columns[c].PropertyPath);
            exportedRows.Add(line);
            row++;
        }

        // Báo cáo gom nhóm (Expander trên màn hình) → 1 dòng đậm "Mặt hàng : X (n)" + tổng nhóm,
        // rồi tới các dòng con — giống thứ tự đang thấy trên lưới.
        var groups = RowsView.Groups;
        if (groups is { Count: > 0 })
        {
            foreach (var group in groups.OfType<CollectionViewGroup>())
            {
                var items = group.Items.OfType<ReportDisplayRow>().ToList();
                if (items.Count == 0) continue;
                worksheet.Cell(row, 1).SetValue($"{items[0].GroupLabel} : {items[0].GroupKey} ({items.Count})");
                for (var c = 0; c < lastCol; c++)
                {
                    var path = columns[c].PropertyPath;
                    if (c == 0 || !SummableColumns.Contains(path)) continue;
                    var sum = items.Sum(i => Convert.ToDecimal(ReadColumnValue(i, path) ?? 0m));
                    WriteCell(row, c + 1, sum, path);
                }
                worksheet.Range(row, 1, row, lastCol).Style.Font.Bold = true;
                row++;
                foreach (var item in items) WriteDataRow(item);
            }
        }
        else
        {
            foreach (var line in RowsView.Cast<ReportDisplayRow>()) WriteDataRow(line);
        }

        // Dòng tổng: "Số dòng = N" + tổng các cột cộng được (giống thanh tổng dưới lưới).
        var footerRow = row;
        worksheet.Cell(footerRow, 1).SetValue($"Số dòng = {exportedRows.Count}");
        for (var c = 1; c < lastCol; c++)
        {
            var path = columns[c].PropertyPath;
            if (!SummableColumns.Contains(path)) continue;
            var sum = exportedRows.Sum(i => Convert.ToDecimal(ReadColumnValue(i, path) ?? 0m));
            WriteCell(footerRow, c + 1, sum, path);
        }
        var footerRange = worksheet.Range(footerRow, 1, footerRow, lastCol);
        footerRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#F2F2F2");
        footerRange.Style.Font.Bold = true;

        // Kẻ ô toàn bảng (tiêu đề cột → dòng tổng).
        var table = worksheet.Range(headerRow, 1, footerRow, lastCol);
        table.Style.Border.OutsideBorder      = thin;
        table.Style.Border.InsideBorder       = thin;
        table.Style.Border.OutsideBorderColor = gridColor;
        table.Style.Border.InsideBorderColor  = gridColor;

        // Độ rộng cột theo nội dung bảng (bỏ dòng 1–2 đang gộp ô, không thì cột A rộng bằng cả tiêu đề).
        worksheet.Columns(1, lastCol).AdjustToContents(headerRow, footerRow);
        foreach (var col in worksheet.Columns(1, lastCol))
            col.Width = Math.Max(col.Width + 2, 10);

        worksheet.SheetView.FreezeRows(headerRow);
        return workbook;
    }

    private FlowDocument BuildReportDocument()
    {
        var doc = new FlowDocument
        {
            FontFamily  = new FontFamily("Segoe UI"),
            FontSize    = 11,
            PagePadding = new Thickness(20),
        };

        doc.Blocks.Add(new Paragraph(new Bold(new Run(ReportTitle)) { FontSize = 18 })
        {
            TextAlignment = TextAlignment.Center,
            Margin        = new Thickness(0, 0, 0, 4),
        });

        doc.Blocks.Add(new Paragraph(new Run(CurrentFilter?.Summary ?? "Tất cả chứng từ"))
        {
            TextAlignment = TextAlignment.Center,
            FontSize      = 12,
            Margin        = new Thickness(0, 0, 0, 12),
        });

        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 4) };
        foreach (var width in new[] { 70, 150, 50, 70, 90, 80, 70, 80, 80, 90 })
            table.Columns.Add(new TableColumn { Width = new GridLength(width) });

        var rowGroup = new TableRowGroup();
        rowGroup.Rows.Add(HeaderRow(
            "Mã hàng", "Tên hàng", "ĐVT",
            "SL bán", "Doanh số bán", "Chiết khấu",
            "SL trả lại", "GT trả lại", "GT giảm giá", "Doanh thu thuần"));

        foreach (var line in BuildExportRows())
        {
            rowGroup.Rows.Add(DataRow(
                line.IsGroupHeader,
                line.ProductCode,
                line.ProductName,
                line.Unit,
                line.QuantitySold.ToString(),
                FormatMoney(line.SalesAmount),
                FormatMoney(line.DiscountAmount),
                line.ReturnQuantity.ToString(),
                FormatMoney(line.ReturnValue),
                FormatMoney(line.DiscountValue),
                FormatMoney(line.NetRevenue)));
        }

        rowGroup.Rows.Add(TotalsRow());
        table.RowGroups.Add(rowGroup);
        doc.Blocks.Add(table);

        return doc;
    }

    private TableRow TotalsRow()
    {
        var row = new TableRow { Background = Brushes.WhiteSmoke };
        row.Cells.Add(BoldCell("Tổng cộng", 3));
        row.Cells.Add(BoldCell(TotalQuantitySold.ToString()));
        row.Cells.Add(BoldCell(FormatMoney(TotalSalesAmount)));
        row.Cells.Add(BoldCell(FormatMoney(TotalDiscountAmount)));
        row.Cells.Add(BoldCell(TotalReturnQuantity.ToString()));
        row.Cells.Add(BoldCell(FormatMoney(TotalReturnValue)));
        row.Cells.Add(BoldCell(string.Empty));
        row.Cells.Add(BoldCell(FormatMoney(TotalNetRevenue)));
        return row;
    }

    private static TableCell BoldCell(string text, int columnSpan = 1)
    {
        var cell = new TableCell(new Paragraph(new Bold(new Run(text))) { TextAlignment = TextAlignment.Center })
        {
            Padding         = new Thickness(4),
            BorderBrush     = Brushes.Black,
            BorderThickness = new Thickness(0.5),
            ColumnSpan      = columnSpan,
        };
        return cell;
    }

    private static TableRow HeaderRow(params string[] headers)
    {
        var row = new TableRow { Background = Brushes.WhiteSmoke };
        foreach (var h in headers)
        {
            row.Cells.Add(new TableCell(new Paragraph(new Bold(new Run(h))) { TextAlignment = TextAlignment.Center })
            {
                Padding         = new Thickness(4),
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
            });
        }
        return row;
    }

    private static TableRow DataRow(bool bold, params string[] values)
    {
        var row = new TableRow { Background = bold ? Brushes.WhiteSmoke : Brushes.Transparent };
        foreach (var v in values)
        {
            Inline content = bold ? new Bold(new Run(v)) : new Run(v);
            row.Cells.Add(new TableCell(new Paragraph(content) { TextAlignment = TextAlignment.Center })
            {
                Padding         = new Thickness(4),
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
            });
        }
        return row;
    }

    private static string FormatMoney(decimal value) => MoneyFormat.Format(value);
}
