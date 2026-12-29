// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopLamour.Core.ViewModels;
using DesktopLamour.Features.HomePage.Customers.Domain.UseCases;
using DesktopLamour.Features.HomePage.Employees.Domain.UseCases;
using DesktopLamour.Features.HomePage.ProductList.Domain.Models;
using DesktopLamour.Features.HomePage.ProductList.Domain.UseCases;
using DesktopLamour.Features.HomePage.Sales.Domain.Models;
using DesktopLamour.Shared.Controls;
using DesktopLamour.Shared.Services;

namespace DesktopLamour.Features.HomePage.Sales.ViewModels;

public partial class SalesOrderReportFilterViewModel : ViewModelBase
{
    private const string AllOption = "Tất cả";

    private readonly IGetProductsUseCase  _getProducts;
    private readonly IGetEmployeesUseCase _getEmployees;
    private readonly IGetCustomersUseCase _getCustomers;

    private List<Product> _allProducts = new();

    // true khi chính code đang gán Kỳ/Từ/Đến — để việc điền ngày theo kỳ không bị coi là người dùng sửa tay.
    private bool _applyingPeriod;

    [ObservableProperty] private bool   _isLoading;
    [ObservableProperty] private bool?   _dialogResult;   // null = hộp đang mở; phải khác false mặc định, nếu không "Hủy bỏ" gán false không bắn PropertyChanged → hộp không đóng
    [ObservableProperty] private bool   _hasError;
    [ObservableProperty] private string _errorMessage = string.Empty;

    [ObservableProperty] private ISearchableItem? _selectedEmployee;
    [ObservableProperty] private ISearchableItem? _selectedCustomer;
    [ObservableProperty] private string?          _selectedUnit;
    [ObservableProperty] private string?          _selectedCategory;
    // 2026-09-16: đổi lại mặc định "Hôm nay" (đảo ngược quyết định 2026-08-31 dùng MonthToDate),
    // đồng bộ lại với các màn chứng từ khác (SalesOrderListViewModel/SalesReturnListViewModel/...).
    [ObservableProperty] private string           _selectedPeriod = SalesOrderReportPeriods.Today;
    [ObservableProperty] private string           _selectedReportType = SalesOrderReportTypes.ByProduct;
    [ObservableProperty] private bool             _areAllProductsSelected;

    [ObservableProperty] private DateTime? _fromDate;
    [ObservableProperty] private DateTime? _toDate;

    public ObservableCollection<ISearchableItem>  Employees    { get; } = new();
    public ObservableCollection<ISearchableItem>  Customers    { get; } = new();
    public ObservableCollection<string>           Units        { get; } = new();
    public ObservableCollection<string>           Categories   { get; } = new();
    public ObservableCollection<ProductCheckItem> ProductItems { get; } = new();
    public IReadOnlyList<string>                  Periods      { get; } = SalesOrderReportPeriods.All;
    public IReadOnlyList<string>                  ReportTypes  { get; } = SalesOrderReportTypes.All;

    public SalesOrderReportFilterViewModel(
        IGetProductsUseCase  getProducts,
        IGetEmployeesUseCase getEmployees,
        IGetCustomersUseCase getCustomers,
        IDateRangeFilterStore dateRangeStore)
    {
        _getProducts    = getProducts;
        _getEmployees   = getEmployees;
        _getCustomers   = getCustomers;
        _dateRangeStore = dateRangeStore;

        ApplyPeriodPreset(SelectedPeriod);
        RestoreDateRange();
    }

    // ── 2026-12-26: nhớ Kỳ/Từ/Đến đã bấm "Đồng ý" tới khi tắt app (IDateRangeFilterStore) ─────────
    // Chọn Kỳ ở ô "Kỳ báo cáo" → nhớ Kỳ (mở lại hôm sau tính theo ngày mới). Tự chọn ngày → nhớ đúng
    // ngày đó, kể cả khi SyncPeriodWithDates gắn nhãn kỳ khớp (vd. "Hôm qua") — nếu nhớ nhãn thì hôm
    // sau ngày sẽ trôi đi, sai ý người dùng.
    private readonly IDateRangeFilterStore _dateRangeStore;
    private bool _datesPickedByHand;

    private static (DateTime From, DateTime To)? PeriodRange(string? period, DateTime today)
        => period is null ? null : SalesOrderReportPeriods.Range(period, today);

    private void RestoreDateRange()
    {
        if (_dateRangeStore.Recall(DateRangeFilterKeys.SalesOrderReport, PeriodRange) is not { } saved) return;
        var wasApplying = _applyingPeriod;
        _applyingPeriod = true;
        FromDate        = saved.From;
        ToDate          = saved.To;
        SelectedPeriod  = saved.Period
                          ?? (saved.From is { } f && saved.To is { } t
                              ? SalesOrderReportPeriods.Match(f, t, DateTime.Today)
                              : null)
                          ?? SalesOrderReportPeriods.Custom;
        _applyingPeriod = wasApplying;
        _datesPickedByHand = saved.Period is null || saved.Period == SalesOrderReportPeriods.Custom;
    }

    private void RememberDateRange()
        => _dateRangeStore.Remember(DateRangeFilterKeys.SalesOrderReport,
            _datesPickedByHand ? SalesOrderReportPeriods.Custom : SelectedPeriod, FromDate, ToDate,
            PeriodRange, SalesOrderReportPeriods.Custom);

    [RelayCommand]
    private async Task LoadLookupsAsync(CancellationToken ct = default)
    {
        IsLoading = true;
        try
        {
            var productTask  = _getProducts.ExecuteAsync(ct);
            var employeeTask = _getEmployees.ExecuteAsync(ct);
            var customerTask = _getCustomers.ExecuteAsync(ct);

            await Task.WhenAll(productTask, employeeTask, customerTask);

            _allProducts = productTask.Result.ToList();

            Employees.Clear();
            foreach (var e in employeeTask.Result) Employees.Add(e);

            Customers.Clear();
            foreach (var c in customerTask.Result) Customers.Add(c);

            Units.Clear();
            Units.Add(AllOption);
            foreach (var u in _allProducts.Select(p => p.Unit)
                         .Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().OrderBy(u => u))
                Units.Add(u);
            SelectedUnit ??= AllOption;

            Categories.Clear();
            Categories.Add(AllOption);
            foreach (var c in _allProducts.Select(p => p.CategoryName)
                         .Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().OrderBy(c => c))
                Categories.Add(c!);
            SelectedCategory ??= AllOption;

            ApplyProductFilter();
        }
        catch (OperationCanceledException) { }
        finally { IsLoading = false; }
    }

    partial void OnSelectedUnitChanged(string? value) => ApplyProductFilter();
    partial void OnSelectedCategoryChanged(string? value) => ApplyProductFilter();
    partial void OnSelectedPeriodChanged(string value)
    {
        if (!_applyingPeriod) _datesPickedByHand = false;   // người dùng chọn Kỳ ở combobox
        ApplyPeriodPreset(value);
    }

    // 2026-12-02: người dùng tự chọn ngày (vd. 30/11) mà ô "Kỳ báo cáo" vẫn hiện "Hôm nay" → số liệu xem
    // theo ngày nhưng nhãn kỳ báo sai. Sửa Từ/Đến thì Kỳ tự chuyển sang kỳ có sẵn khớp khoảng ngày đó
    // (vd. 30/11 khi hôm nay 01/12 → "Hôm qua"), không kỳ nào khớp thì "Tùy chỉnh".
    partial void OnFromDateChanged(DateTime? value) => SyncPeriodWithDates();
    partial void OnToDateChanged(DateTime? value)   => SyncPeriodWithDates();

    private void SyncPeriodWithDates()
    {
        if (_applyingPeriod) return;
        _datesPickedByHand = true;

        var target = FromDate is { } from && ToDate is { } to
            ? SalesOrderReportPeriods.Match(from, to, DateTime.Today, SelectedPeriod) ?? SalesOrderReportPeriods.Custom
            : SalesOrderReportPeriods.Custom;
        if (target == SelectedPeriod) return;

        var wasApplying = _applyingPeriod;
        _applyingPeriod = true;
        SelectedPeriod  = target;   // "Tùy chỉnh" → Range = null nên không ghi đè ngày vừa nhập
        _applyingPeriod = wasApplying;
    }

    partial void OnAreAllProductsSelectedChanged(bool value)
    {
        foreach (var item in ProductItems) item.IsSelected = value;
    }

    private static bool IsAnyOption(string? value) => string.IsNullOrEmpty(value) || value == AllOption;

    private void ApplyProductFilter()
    {
        var filtered = _allProducts.Where(p =>
            (IsAnyOption(SelectedUnit) || p.Unit == SelectedUnit) &&
            (IsAnyOption(SelectedCategory) || p.CategoryName == SelectedCategory));

        ProductItems.Clear();
        foreach (var p in filtered.OrderBy(p => p.Code))
            ProductItems.Add(new ProductCheckItem(p));

        AreAllProductsSelected = false;
    }

    private void ApplyPeriodPreset(string period)
    {
        if (SalesOrderReportPeriods.Range(period, DateTime.Today) is not { } range) return;

        var wasApplying = _applyingPeriod;
        _applyingPeriod = true;
        FromDate = range.From;
        ToDate   = range.To;
        _applyingPeriod = wasApplying;
    }

    // 2026-12-02: "Đồng ý" chỉ chạy khi đã chọn đủ từng bước — kỳ/ngày hợp lệ và ít nhất 1 mặt hàng.
    // Trước đây để trống mặt hàng / ngày vẫn xem được báo cáo (BuildFilter coi rỗng là "tất cả").
    [RelayCommand]
    private void Submit()
    {
        HasError = false;
        if (FromDate is null || ToDate is null)
        {
            HasError = true; ErrorMessage = "Vui lòng chọn Từ ngày và Đến ngày."; return;
        }
        if (FromDate > ToDate)
        {
            HasError = true; ErrorMessage = "Từ ngày phải trước hoặc bằng Đến ngày."; return;
        }
        if (!ProductItems.Any(p => p.IsSelected))
        {
            HasError = true; ErrorMessage = "Vui lòng chọn ít nhất một mặt hàng."; return;
        }
        RememberDateRange();
        DialogResult = true;
    }

    [RelayCommand]
    private void Cancel() => DialogResult = false;

    [RelayCommand]
    private void ClearFilters()
    {
        HasError            = false;
        SelectedEmployee    = null;
        SelectedCustomer    = null;
        SelectedUnit        = AllOption;
        SelectedCategory    = AllOption;
        SelectedReportType  = SalesOrderReportTypes.ByProduct;
        SelectedPeriod      = SalesOrderReportPeriods.Custom;
        FromDate = null;
        ToDate   = null;
        foreach (var item in ProductItems) item.IsSelected = false;
    }

    public SalesOrderReportFilter BuildFilter()
    {
        var selected = ProductItems.Where(p => p.IsSelected).ToList();
        return new SalesOrderReportFilter
        {
            ReportType    = SelectedReportType,
            ProductIds    = selected.Select(p => p.Id).ToList(),
            ProductLabels = selected.Select(p => $"{p.Code} — {p.Name}").ToList(),
            EmployeeId    = SelectedEmployee?.Id,
            EmployeeLabel = SelectedEmployee?.DisplayText,
            CustomerId    = SelectedCustomer?.Id,
            CustomerLabel = SelectedCustomer?.DisplayText,
            Unit          = IsAnyOption(SelectedUnit) ? null : SelectedUnit,
            Category      = IsAnyOption(SelectedCategory) ? null : SelectedCategory,
            FromDate      = FromDate,
            ToDate        = ToDate,
        };
    }
}
