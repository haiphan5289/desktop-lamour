// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using ClosedXML.Excel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopLamour.Core.Navigation;
using DesktopLamour.Core.ViewModels;
using DesktopLamour.Features.HomePage.SalesReturn.Domain.Models;
using DesktopLamour.Features.HomePage.SalesReturn.Domain.UseCases;
using DesktopLamour.Features.HomePage.SalesReturn.Views;
using DesktopLamour.Features.HomePage.Warehouse.Domain.UseCases;
using DesktopLamour.Shared.Models;
using DesktopLamour.Shared.Services;
using DesktopLamour.Shared.Utilities;
using Microsoft.Win32;

namespace DesktopLamour.Features.HomePage.SalesReturn.ViewModels;

public partial class SalesReturnListViewModel : ViewModelBase
{
    private static readonly TimeSpan SearchDebounceDelay = TimeSpan.FromMilliseconds(400);

    // "Hàng bán bị trả lại" liên kết Phiếu Nhập Kho qua Reference=DocumentNumber + ReceiptType=2
    // (ReturnedGoods) — không có FK thật, khớp đúng cách CreateSalesReturnWarehouseReceiptUseCase
    // (BE) và SalesReturnViewModel.EnsureWarehouseReceiptPrintedAsync (WPF popup) đã dedup.
    private const int ReturnedGoodsReceiptType = 2;

    private readonly INavigationService              _navigationService;
    private readonly IGetSalesReturnsUseCase         _getReturns;
    private readonly IDeleteSalesReturnUseCase       _deleteReturn;
    private readonly IUnconfirmSalesReturnUseCase    _unconfirmReturn;
    private readonly IConfirmSalesReturnUseCase      _confirmReturn;
    private readonly IDuplicateSalesReturnUseCase    _duplicateReturn;
    private readonly IGetWarehouseReceiptsUseCase    _getWarehouseReceipts;
    private readonly Func<SalesReturnWindow>         _formWindowFactory;
    private readonly DebounceDispatcher              _searchDebounce = new();

    [ObservableProperty] private bool                  _isLoading;
    [ObservableProperty] private bool                  _hasError;
    [ObservableProperty] private string                _errorMessage    = string.Empty;
    [ObservableProperty] private bool                  _hasSalesReturns;
    [ObservableProperty] private SalesReturnListItem?  _selectedReturn;

    // Hàng tổng cộng cuối lưới — Σ trên toàn bộ danh sách đã tải (giống SalesOrderListViewModel).
    [ObservableProperty] private int     _totalCount;
    [ObservableProperty] private decimal _totalGrossSum;
    [ObservableProperty] private decimal _totalDiscountSum;
    [ObservableProperty] private decimal _totalTaxSum;
    [ObservableProperty] private decimal _totalPaymentSum;
    // 2026-09-16: đổi lại mặc định "Hôm nay" (đảo ngược quyết định 2026-08-31 "Đầu tháng đến hiện
    // tại"), khớp SelectedPeriod bên dưới. Field initializer chạy trước constructor nên không kích
    // hoạt OnSelectedPeriodChanged — phải tự set FromDate/ToDate ở đây cho khớp SelectedPeriod.
    [ObservableProperty] private DateTime? _filterFromDate = DateTime.Today;
    [ObservableProperty] private DateTime? _filterToDate   = DateTime.Today;

    // 1 ô tìm kiếm chung (AND với FilterFromDate/FilterToDate ở trên) — khớp OR trên các trường
    // text chính, không phân biệt hoa/thường. Lọc chạy dưới SQL (server-side) — xem LoadSalesReturnsAsync.
    [ObservableProperty] private string _searchText = string.Empty;

    // "Kỳ" — chọn nhanh khoảng ngày (theo mẫu MISA), giống hệt AccountingViewModel.PeriodOptions.
    // Đổi Period ghi đè FilterFromDate/FilterToDate, 2 property đó vốn đã tự reload danh sách
    // (xem OnFilterFromDateChanged/OnFilterToDateChanged bên dưới) nên không cần gọi lại thủ công.
    public static string[] PeriodOptions { get; } =
        { "Tùy chọn", "Hôm nay", "Hôm qua", "Tuần này", "Tháng này", "Tháng trước", "Quý này", "Năm nay", "Đầu tháng đến hiện tại" };

    [ObservableProperty] private string _selectedPeriod = "Hôm nay";

    // Lọc Trạng thái/Kiêm phiếu nhập + filter theo từng cột áp lên dữ liệu ĐÃ tải (client-side, qua
    // SalesReturnsView) — không gọi lại BE, khác với FilterFromDate/ToDate/SearchText ở trên vốn đã
    // lọc server-side sẵn (xem ISalesReturnService.GetAllAsync). Cùng pattern AccountingViewModel.
    // 2026-09-09: thêm lại StatusOptions/FilterStatus (đã bỏ lúc "mọi chứng từ luôn Đã ghi sổ") —
    // nút "Bỏ ghi" mới tái kích hoạt Draft thật nên cột/filter Trạng thái lại có ý nghĩa phân biệt.
    // 2026-09-11: gộp "Nháp" và "Treo" thành 1 lựa chọn "Treo" duy nhất (theo yêu cầu, xem
    // SalesReturnListItem.IsHeld) — trước đó cùng ngày từng tách thành 2 lựa chọn riêng, nay hợp
    // nhất lại vì BE không còn phân biệt 2 trạng thái này nữa.
    public static string[] StatusOptions      { get; } = { "Tất cả", "Đã ghi sổ", "Treo" };
    public static string[] HasReceiptOptions  { get; } = { "Tất cả", "Có", "Chưa" };

    [ObservableProperty] private string _filterStatus     = "Tất cả";
    [ObservableProperty] private string _filterHasReceipt = "Tất cả";

    // ── Per-column filter row, embedded trực tiếp trong header DataGrid (không popup) — cùng
    // pattern AccountingViewModel/SalesOrderReportDetailView, tái dùng ColumnFilterModels.
    [ObservableProperty] private string _filterDocumentNumber = string.Empty;
    [ObservableProperty] private string _filterCustomerName   = string.Empty;
    [ObservableProperty] private string _filterEmployeeName   = string.Empty;
    [ObservableProperty] private string _filterDescription    = string.Empty;
    [ObservableProperty] private string _filterReturnType     = string.Empty;

    partial void OnFilterDocumentNumberChanged(string value) => SalesReturnsView.Refresh();
    partial void OnFilterCustomerNameChanged(string value)   => SalesReturnsView.Refresh();
    partial void OnFilterEmployeeNameChanged(string value)   => SalesReturnsView.Refresh();
    partial void OnFilterDescriptionChanged(string value)    => SalesReturnsView.Refresh();
    partial void OnFilterReturnTypeChanged(string value)     => SalesReturnsView.Refresh();
    partial void OnFilterStatusChanged(string value)         => SalesReturnsView.Refresh();
    partial void OnFilterHasReceiptChanged(string value)     => SalesReturnsView.Refresh();

    public DateColumnFilter    AccountingDateFilter { get; } = new();
    public DateColumnFilter    DocumentDateFilter   { get; } = new();
    public NumericColumnFilter TotalAmountFilter    { get; } = new();
    public NumericColumnFilter TotalDiscountFilter  { get; } = new();
    public NumericColumnFilter TotalPaymentFilter   { get; } = new();

    private void WireColumnFilters()
    {
        AccountingDateFilter.Changed = SalesReturnsView.Refresh;
        DocumentDateFilter.Changed   = SalesReturnsView.Refresh;
        TotalAmountFilter.Changed    = SalesReturnsView.Refresh;
        TotalDiscountFilter.Changed  = SalesReturnsView.Refresh;
        TotalPaymentFilter.Changed   = SalesReturnsView.Refresh;
    }

    public ObservableCollection<SalesReturnListItem> SalesReturns { get; } = new();

    public ICollectionView SalesReturnsView { get; }

    private bool HasSelection => SelectedReturn is not null;
    // Đã bỏ vòng đời Nháp (2026-09-07): sửa/xóa được mọi chứng từ đã lưu.
    private bool CanEditSelected => HasSelection;
    // "Bỏ ghi" chỉ khả dụng khi CHỌN 1 dòng VÀ dòng đó đang thật sự Confirmed — khớp đúng
    // CanExecute=IsConfirmed của UnconfirmCommand trong popup (SalesReturnViewModel).
    private bool CanUnconfirmSelected => SelectedReturn is { IsConfirmed: true };
    // "Ghi sổ" thẳng từ danh sách — mirror CanUnconfirmSelected, chỉ khả dụng khi dòng đang chọn
    // CHƯA Confirmed (Treo, sau khi gộp Nháp+Treo — xem SalesReturnListItem.IsHeld cùng ngày).
    private bool CanConfirmSelected => SelectedReturn is { IsHeld: true };

    public SalesReturnListViewModel(
        INavigationService           navigationService,
        IGetSalesReturnsUseCase      getReturns,
        IDeleteSalesReturnUseCase    deleteReturn,
        IUnconfirmSalesReturnUseCase unconfirmReturn,
        IConfirmSalesReturnUseCase   confirmReturn,
        IDuplicateSalesReturnUseCase duplicateReturn,
        IGetWarehouseReceiptsUseCase getWarehouseReceipts,
        Func<SalesReturnWindow>      formWindowFactory,
        IDateRangeFilterStore        dateRangeStore)
    {
        _dateRangeStore        = dateRangeStore;
        _navigationService     = navigationService;
        _getReturns            = getReturns;
        _deleteReturn          = deleteReturn;
        _unconfirmReturn       = unconfirmReturn;
        _confirmReturn         = confirmReturn;
        _duplicateReturn       = duplicateReturn;
        _getWarehouseReceipts  = getWarehouseReceipts;
        _formWindowFactory     = formWindowFactory;

        // 2026-12-26: đã chọn Kỳ/ngày trong phiên này → mở lại giữ nguyên. Gán thẳng backing field
        // (chưa bind view) để không bắn reload trong constructor.
        if (_dateRangeStore.Recall(DateRangeFilterKeys.SalesReturnList, StandardDatePeriods.Range) is { } saved)
        {
            _selectedPeriod = saved.Period ?? StandardDatePeriods.Custom;
            _filterFromDate = saved.From;
            _filterToDate   = saved.To;
        }

        SalesReturnsView = CollectionViewSource.GetDefaultView(SalesReturns);
        SalesReturnsView.Filter = FilterItem;
        WireColumnFilters();
    }

    partial void OnSelectedReturnChanged(SalesReturnListItem? value)
    {
        ViewSalesReturnCommand.NotifyCanExecuteChanged();
        EditSalesReturnCommand.NotifyCanExecuteChanged();
        DeleteSalesReturnCommand.NotifyCanExecuteChanged();
        UnconfirmSalesReturnCommand.NotifyCanExecuteChanged();
        ConfirmSalesReturnCommand.NotifyCanExecuteChanged();
        DuplicateSalesReturnCommand.NotifyCanExecuteChanged();
    }

    // Đổi ngày là thao tác rời rạc (không gõ liên tục như SearchText) — reload ngay, không debounce.
    partial void OnFilterFromDateChanged(DateTime? value) => OnFilterDateChanged();
    partial void OnFilterToDateChanged(DateTime? value)   => OnFilterDateChanged();

    private void OnFilterDateChanged()
    {
        if (_suppressDateReload) return;
        // 2026-12-26: tự chỉnh Từ/Đến lệch khỏi Kỳ → Kỳ chuyển "Tùy chọn" (Range = null nên không ghi đè ngày).
        if (SelectedPeriod != StandardDatePeriods.Custom
            && StandardDatePeriods.Range(SelectedPeriod, DateTime.Today) is { } range
            && (range.From != FilterFromDate?.Date || range.To != FilterToDate?.Date))
            SelectedPeriod = StandardDatePeriods.Custom;
        RememberDateRange();
        _ = LoadSalesReturnsCommand.ExecuteAsync(null);
    }

    // ── 2026-12-26: nhớ Kỳ/Từ/Đến tới khi tắt app (IDateRangeFilterStore) ─────────────────────────
    private readonly IDateRangeFilterStore _dateRangeStore;
    // Đang gán cả 2 ngày khi đổi Kỳ → tải đúng 1 lần sau khi gán xong (trước đây tải 2 lần).
    private bool _suppressDateReload;

    private void RememberDateRange()
        => _dateRangeStore.Remember(DateRangeFilterKeys.SalesReturnList, SelectedPeriod, FilterFromDate, FilterToDate,
            StandardDatePeriods.Range, StandardDatePeriods.Custom);

    // Lọc giờ chạy dưới SQL (server-side) thay vì trong RAM — gõ liên tục sẽ bắn 1 HTTP request mỗi
    // ký tự nếu không debounce. Chờ người dùng ngừng gõ 400ms rồi mới gọi lại API.
    partial void OnSearchTextChanged(string value)
        => _searchDebounce.Debounce(SearchDebounceDelay, ct => LoadSalesReturnsAsync(ct));

    partial void OnSelectedPeriodChanged(string value)
    {
        var previousFrom = FilterFromDate;
        var previousTo   = FilterToDate;
        if (StandardDatePeriods.Range(value, DateTime.Today) is { } range)   // "Tùy chọn": giữ ngày
        {
            _suppressDateReload = true;
            try
            {
                FilterFromDate = range.From;
                FilterToDate   = range.To;
            }
            finally { _suppressDateReload = false; }
        }

        RememberDateRange();
        if (FilterFromDate != previousFrom || FilterToDate != previousTo)
            _ = LoadSalesReturnsCommand.ExecuteAsync(null);
    }

    private bool FilterItem(object obj)
    {
        if (obj is not SalesReturnListItem item) return false;

        if (FilterStatus == "Đã ghi sổ" && !item.IsConfirmed) return false;
        if (FilterStatus == "Treo"      && !item.IsHeld)      return false;

        if (FilterHasReceipt == "Có"    && !item.HasLinkedWarehouseReceipt) return false;
        if (FilterHasReceipt == "Chưa"  &&  item.HasLinkedWarehouseReceipt) return false;

        return Matches(FilterDocumentNumber, item.DocumentNumber)
            && Matches(FilterCustomerName, item.CustomerName)
            && Matches(FilterEmployeeName, item.EmployeeName ?? "")
            && Matches(FilterDescription, item.Description ?? "")
            && Matches(FilterReturnType, item.DocumentTypeLabel)
            && AccountingDateFilter.Matches(item.AccountingDate)
            && DocumentDateFilter.Matches(item.DocumentDate)
            && TotalAmountFilter.Matches(item.TotalAmount)
            && TotalDiscountFilter.Matches(item.TotalDiscount)
            && TotalPaymentFilter.Matches(item.TotalPayment);
    }

    private static bool Matches(string filter, string cellText)
        => string.IsNullOrWhiteSpace(filter)
        || cellText.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase);

    // Lọc đã tự áp dụng ngay khi đổi ngày/tìm kiếm (live filter) — nút "Lọc" chỉ để người dùng có
    // affordance rõ ràng để bấm, giống hàng lọc màn Chứng từ bán hàng.
    [RelayCommand]
    private async Task Filter() => await LoadSalesReturnsAsync();

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    [RelayCommand]
    private void DismissError() => HasError = false;

    [RelayCommand]
    private async Task LoadSalesReturnsAsync(CancellationToken ct = default)
    {
        IsLoading    = true;
        HasError     = false;
        ErrorMessage = string.Empty;
        try
        {
            var items = await _getReturns.ExecuteAsync(FilterFromDate, FilterToDate, SearchText, ct);

            SalesReturns.Clear();
            foreach (var dto in items
                         .Select(SalesReturnListItem.FromDto)
                         .OrderByDescending(o => o.DocumentDate))
                SalesReturns.Add(dto);

            HasSalesReturns  = SalesReturns.Count > 0;
            TotalCount        = SalesReturns.Count;
            TotalGrossSum     = SalesReturns.Sum(r => r.TotalAmount);
            TotalDiscountSum  = SalesReturns.Sum(r => r.TotalDiscount);
            TotalTaxSum       = SalesReturns.Sum(r => r.TotalTax);
            TotalPaymentSum   = SalesReturns.Sum(r => r.TotalPayment);

            // "Kiêm phiếu nhập" — không có trong response, tính lại client-side bằng cách so khớp
            // với danh sách WarehouseReceipt hiện có. Lỗi ở bước này không nên chặn hiển thị danh
            // sách chính (cột này để trống/false nếu không tải được).
            try
            {
                var receipts = await _getWarehouseReceipts.ExecuteAsync(ct);
                var linkedDocNumbers = receipts
                    .Where(r => r.ReceiptType == ReturnedGoodsReceiptType && !string.IsNullOrEmpty(r.Reference))
                    .Select(r => r.Reference!)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var item in SalesReturns)
                    item.HasLinkedWarehouseReceipt = linkedDocNumbers.Contains(item.DocumentNumber);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Không thể tải danh sách phiếu nhập kho để tính 'Kiêm phiếu nhập': {ex.Message}");
            }

            SalesReturnsView.Refresh();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = $"Không thể tải dữ liệu: {ex.Message}";
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task AddSalesReturnAsync(CancellationToken ct = default)
    {
        var window = _formWindowFactory();
        window.Initialize(null);
        if (window.ShowDialog() == true)
            await LoadSalesReturnsCommand.ExecuteAsync(null);
    }

    // "Xem" — mở đúng popup Sửa nhưng KHÔNG đòi hỏi Nháp (khác Sửa): xem được cả chứng từ đã Ghi
    // sổ. Chứng từ Confirmed tự bất biến ở phía BE (UpdateSalesReturnUseCase chặn 400), nên không
    // cần dựng riêng 1 chế độ chỉ-đọc — mở thẳng cùng popup, tương tự AccountingViewModel.ViewEntry.
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task ViewSalesReturnAsync(CancellationToken ct = default)
    {
        if (SelectedReturn is null) return;

        var window = _formWindowFactory();
        window.Initialize(SelectedReturn.Original);
        var siblings = SalesReturns.Select(r => r.Original).ToList();
        window.SetSiblingContext(siblings, siblings.IndexOf(SelectedReturn.Original));
        if (window.ShowDialog() == true)
            await LoadSalesReturnsCommand.ExecuteAsync(null);
    }

    [RelayCommand(CanExecute = nameof(CanEditSelected))]
    private async Task EditSalesReturnAsync(CancellationToken ct = default)
    {
        if (SelectedReturn is null) return;

        var window = _formWindowFactory();
        window.Initialize(SelectedReturn.Original);
        // Cho phép Trước/Sau/Thêm duyệt ngay trong popup theo đúng danh sách đang hiển thị.
        var siblings = SalesReturns.Select(r => r.Original).ToList();
        window.SetSiblingContext(siblings, siblings.IndexOf(SelectedReturn.Original));
        if (window.ShowDialog() == true)
            await LoadSalesReturnsCommand.ExecuteAsync(null);
    }

    [RelayCommand(CanExecute = nameof(CanEditSelected))]
    private async Task DeleteSalesReturnAsync(CancellationToken ct = default)
    {
        if (SelectedReturn is null) return;

        var confirm = MessageBox.Show(
            $"Bạn có chắc muốn xóa chứng từ '{SelectedReturn.DocumentNumber}'?",
            "Xác nhận xóa",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            await _deleteReturn.ExecuteAsync(SelectedReturn.Id, ct);
            SelectedReturn = null;
            await LoadSalesReturnsAsync(ct); // tự quản lý IsLoading — reload theo đúng filter đang xem
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = $"Xóa thất bại: {ex.Message}";
        }
    }

    // "Bỏ ghi" thẳng từ danh sách — dùng chung IUnconfirmSalesReturnUseCase với popup
    // (SalesReturnViewModel.UnconfirmAsync), không mở popup trước. BE tự hoàn tác tồn kho + trả
    // Status=Draft; reload lại danh sách để cập nhật màu highlight dòng (DataGrid.RowStyle,
    // xem SalesReturnListView.xaml) và filter "Trạng thái".
    // 2026-09-11: bỏ hẳn dialog xác nhận Yes/No — bấm là vào thẳng, không hỏi lại (theo yêu cầu).
    // Popup chi tiết (SalesReturnViewModel.ToggleConfirmAsync) KHÔNG đổi, vẫn còn cảnh báo riêng.
    [RelayCommand(CanExecute = nameof(CanUnconfirmSelected))]
    private async Task UnconfirmSalesReturnAsync(CancellationToken ct = default)
    {
        if (SelectedReturn is null) return;

        try
        {
            await _unconfirmReturn.ExecuteAsync(SelectedReturn.Id, ct);
            await LoadSalesReturnsAsync(ct); // tự quản lý IsLoading — reload theo đúng filter đang xem
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = $"Bỏ ghi thất bại: {ex.Message}";
        }
    }

    // "Ghi sổ" thẳng từ danh sách — mirror UnconfirmSalesReturnAsync ở trên (dùng chung
    // IConfirmSalesReturnUseCase với popup, không mở popup trước, không hỏi xác nhận, reload lại
    // danh sách sau khi xong). Thêm 2026-09-11 theo yêu cầu — trước đó danh sách chỉ có "Bỏ ghi",
    // không có action "Ghi sổ" tương ứng dù popup đã có (qua nút toggle).
    [RelayCommand(CanExecute = nameof(CanConfirmSelected))]
    private async Task ConfirmSalesReturnAsync(CancellationToken ct = default)
    {
        if (SelectedReturn is null) return;

        try
        {
            await _confirmReturn.ExecuteAsync(SelectedReturn.Id, ct);
            await LoadSalesReturnsAsync(ct); // tự quản lý IsLoading — reload theo đúng filter đang xem
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = $"Ghi sổ thất bại: {ex.Message}";
        }
    }

    // "Nhân bản" — mirror SalesOrderListViewModel.DuplicateSalesOrderAsync: tạo NGAY 1 chứng từ trả
    // hàng mới (số chứng từ tự sinh, ngày = hôm nay, cùng khách hàng/dòng hàng) qua
    // DuplicateSalesReturnUseCase. BE tái dùng CreateSalesReturnUseCase (Cất = Ghi sổ ngay) rồi tự
    // gọi Unconfirm ngay sau đó — bản sao luôn dừng ở Treo, không tự kèm phiếu nhập kho.
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DuplicateSalesReturnAsync(CancellationToken ct = default)
    {
        if (SelectedReturn is null) return;

        // Chụp lại trước — LoadSalesReturnsAsync bên dưới build lại SalesReturns, khiến
        // DataGrid.SelectedItem (two-way bind SelectedReturn) rơi về null ngay khi collection đổi.
        var sourceId             = SelectedReturn.Id;
        var sourceDocumentNumber = SelectedReturn.DocumentNumber;

        try
        {
            var duplicated = await _duplicateReturn.ExecuteAsync(sourceId, ct);
            await LoadSalesReturnsAsync(ct); // tự quản lý IsLoading — reload theo đúng filter đang xem

            MessageBox.Show(
                $"Đã nhân bản chứng từ '{sourceDocumentNumber}' thành '{duplicated.DocumentNumber}'.",
                "Nhân bản thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Nhân bản thất bại", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // Xuất đúng những dòng đang hiển thị trên lưới (đã áp mọi filter), không phải toàn bộ SalesReturns.
    [RelayCommand]
    private void ExportExcel()
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Filter   = "Excel Files|*.xlsx",
                FileName = $"ChungTuHangBanBiTraLai_{DateTime.Now:yyyyMMdd}.xlsx",
            };
            if (dialog.ShowDialog() != true) return;

            using var workbook  = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Hàng bán bị trả lại");

            string[] headers =
            {
                "Loại chứng từ", "Số chứng từ", "Ngày hạch toán", "Ngày chứng từ", "Khách hàng",
                "Nhân viên", "Diễn giải", "Tổng tiền hàng", "Tổng CK", "Tiền thuế GTGT", "Tổng thanh toán",
                "Trạng thái", "Kiêm phiếu nhập",
            };
            for (var i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value           = headers[i];
                cell.Style.Font.Bold = true;
            }

            var row = 2;
            foreach (var item in SalesReturnsView.Cast<SalesReturnListItem>())
            {
                worksheet.Cell(row, 1).Value  = item.DocumentTypeLabel;
                worksheet.Cell(row, 2).Value  = item.DocumentNumber;
                worksheet.Cell(row, 3).Value  = item.AccountingDate;
                worksheet.Cell(row, 4).Value  = item.DocumentDate;
                worksheet.Cell(row, 5).Value  = item.CustomerName;
                worksheet.Cell(row, 6).Value  = item.EmployeeName;
                worksheet.Cell(row, 7).Value  = item.Description;
                worksheet.Cell(row, 8).Value  = item.TotalAmount;
                worksheet.Cell(row, 9).Value  = item.TotalDiscount;
                worksheet.Cell(row, 10).Value = item.TotalTax;
                worksheet.Cell(row, 11).Value = item.TotalPayment;
                worksheet.Cell(row, 12).Value = item.StatusLabel;
                worksheet.Cell(row, 13).Value = item.HasLinkedWarehouseReceipt ? "Có" : "Chưa";
                row++;
            }

            worksheet.Columns().AdjustToContents();
            workbook.SaveAs(dialog.FileName);

            MessageBox.Show("Đã xuất file thành công.", "Xuất Excel",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Xuất Excel thất bại", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
