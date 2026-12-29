// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopLamour.Core.ViewModels;
using DesktopLamour.Features.HomePage.AccountSettings.Domain.UseCases;
using DesktopLamour.Features.HomePage.Accounting.Data.Services.Dtos;
using DesktopLamour.Features.HomePage.Accounting.Domain.Models;
using DesktopLamour.Features.HomePage.Accounting.Domain.UseCases;
using DesktopLamour.Features.HomePage.Accounting.Views;
using DesktopLamour.Features.HomePage.Customers.Domain.UseCases;
using DesktopLamour.Features.HomePage.Employees.Domain.UseCases;
using DesktopLamour.Features.HomePage.Employees.Views;
using DesktopLamour.Features.HomePage.Sales.Domain.UseCases;
using DesktopLamour.Features.HomePage.Sales.Views;
using DesktopLamour.Shared.Controls;
using DesktopLamour.Shared.Converters;
using Microsoft.Extensions.Logging;
using Customer = DesktopLamour.Features.HomePage.Customers.Domain.Models.Customer;

namespace DesktopLamour.Features.HomePage.Accounting.ViewModels;

public partial class ReceiptViewModel : ViewModelBase
{
    // 2026-09-26: hiện sẵn N dòng trống để gõ ngay — xem ghi chú đầy đủ ở
    // PaymentViewModel.InitialEmptyLineCount (cùng lý do, cùng giá trị).
    private const int InitialEmptyLineCount = 50;
    public event Action? ReceiptSaved;
    public event Action? RequestClose;
    private readonly IGetReceiptsUseCase      _getReceipts;
    private readonly IGetReceiptByIdUseCase   _getReceiptById;
    private readonly ICreateReceiptUseCase    _createReceipt;
    private readonly IUpdateReceiptUseCase    _updateReceipt;
    private readonly IDeleteReceiptUseCase    _deleteReceipt;
    private readonly IConfirmReceiptUseCase   _confirmReceipt;
    private readonly IUnconfirmReceiptUseCase _unconfirmReceipt;
    private readonly IGetNextReceiptCodeUseCase _getNextCode;
    private readonly IGetCustomersUseCase     _getCustomers;
    private readonly IGetEmployeesUseCase     _getEmployees;
    private readonly IGetAccountSettingsUseCase _getAccountSettings;
    private readonly Func<EmployeeFormWindow> _employeeFormWindowFactory;
    private readonly Func<ReceiptPrintWindow> _printWindowFactory;
    // 2026-12-26 — "Tham chiếu" gắn hóa đơn bán hàng (khớp MISA): chọn khách → bấm "…" ra các hóa đơn
    // còn nợ của khách để tick; mỗi số BH hiện dạng link mở lại hóa đơn (chỉ xem). Cross-feature
    // Accounting → Sales giống BulkCustomerReceiptViewModel.
    private readonly IGetOutstandingSalesOrdersUseCase _getOutstandingOrders;
    private readonly IGetSalesOrdersByIdsUseCase       _getSalesOrdersByIds;
    private readonly IGetSalesOrderByIdUseCase         _getSalesOrderById;
    private readonly Func<SalesOrderWindow>            _salesOrderWindowFactory;
    private readonly Func<ReceiptSalesOrderPickerWindow> _pickerWindowFactory;
    private readonly ILogger<ReceiptViewModel> _logger;

    // Cửa sổ đang chứa ViewModel (ReceiptWindow tự gán) — popup con lấy làm Owner để căn giữa đúng
    // cửa sổ phiếu (cùng lý do BulkCustomerReceiptViewModel.HostWindow).
    public Window? HostWindow { get; set; }
    private Window? PopupOwner => HostWindow is { IsVisible: true } ? HostWindow : Application.Current.MainWindow;

    // ── State ──────────────────────────────────────────────────────────────
    [ObservableProperty] private bool    _isBusy;
    [ObservableProperty] private bool    _hasError;
    [ObservableProperty] private string  _errorMessage = string.Empty;
    [ObservableProperty] private bool    _isEditing;

    // ── Header — Thông tin chung ──────────────────────────────────────────
    // 2026-10-01 (khớp MISA): "Đối tượng" là 1 ô tìm chung Khách hàng + Nhân viên, giống Phiếu chi
    // (Phiếu chi có thêm Nhà cung cấp).
    [ObservableProperty] private ISearchableItem? _selectedPartner;
    [ObservableProperty] private IReadOnlyList<ISearchableItem> _partnerItems = Array.Empty<ISearchableItem>();
    [ObservableProperty] private string  _payerName             = string.Empty;
    [ObservableProperty] private string? _address;
    [ObservableProperty] private string  _selectedPaymentReason = DefaultPaymentReason;
    [ObservableProperty] private string? _reasonDetail;
    [ObservableProperty] private ISearchableItem? _selectedCollectorEmployee;
    [ObservableProperty] private string? _attachment;
    [ObservableProperty] private string? _reference;

    // Các hóa đơn bán hàng đang gắn vào phiếu (lấy từ dòng hạch toán có SalesOrderId + Số tiền ≠ 0) —
    // hiện thay ô chữ Tham chiếu, mỗi số là 1 link. Không có hóa đơn nào thì ô Tham chiếu vẫn là ô chữ
    // gõ tự do như cũ.
    public ObservableCollection<ReceiptReferenceLink> ReferenceOrders { get; } = new();
    [ObservableProperty] private bool _hasReferenceOrders;
    // Chuỗi Tham chiếu do chính bộ chọn hóa đơn ghi ra lần gần nhất — bỏ hết hóa đơn thì chỉ xoá ô
    // Tham chiếu nếu nó vẫn còn đúng chuỗi đó (không xoá chữ người dùng tự gõ).
    private string? _generatedReference;
    // PopulateFormFromCurrent gán SelectedPartner khi Entries còn là dòng của phiếu trước — chặn
    // OnSelectedPartnerChanged gỡ nhầm link hóa đơn lúc đó.
    private bool _isPopulating;

    public bool IsCustomerPartner => SelectedPartner is Customer;
    private bool CanPickReference => IsEditable && SelectedPartner is Customer;

    // ── Chứng từ ──────────────────────────────────────────────────────────
    [ObservableProperty] private DateTime _accountingDate = DateTime.Today;
    [ObservableProperty] private DateTime _documentDate   = DateTime.Today;
    [ObservableProperty] private string   _documentNumber = "PT00067";

    // ── Computed ──────────────────────────────────────────────────────────
    [ObservableProperty] private decimal _totalAmount;
    [ObservableProperty] private string  _entrySummary = "Số dòng = 0";

    // ── Data ──────────────────────────────────────────────────────────────
    [ObservableProperty] private ReceiptResponseDto? _currentReceipt;
    [ObservableProperty] private IEnumerable<ReceiptResponseDto> _receiptList = Enumerable.Empty<ReceiptResponseDto>();

    partial void OnCurrentReceiptChanged(ReceiptResponseDto? value)
    {
        OnPropertyChanged(nameof(CanPrint));
        PrintCommand.NotifyCanExecuteChanged();
        NavigatePrevCommand.NotifyCanExecuteChanged();
        NavigateNextCommand.NotifyCanExecuteChanged();
        NotifyEditStateChanged();
    }

    partial void OnIsEditingChanged(bool value) => NotifyEditStateChanged();

    private void NotifyEditStateChanged()
    {
        OnPropertyChanged(nameof(IsConfirmed));
        OnPropertyChanged(nameof(IsEditable));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(UnpostButtonLabel));
        EditCommand.NotifyCanExecuteChanged();
        SaveCommand.NotifyCanExecuteChanged();
        ToggleConfirmCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
        PickReferenceOrdersCommand.NotifyCanExecuteChanged();
    }

    // CanExecute cho NavigatePrev/NavigateNextCommand — WPF tự disable (mờ) nút khi đang ở
    // đầu/cuối danh sách, không phải ẩn hẳn (nút vẫn nằm đúng chỗ trong toolbar).
    public bool CanNavigatePrev => _currentIndex > 0;
    public bool CanNavigateNext => _currentIndex >= 0 && _currentIndex < _receiptListCache.Count - 1;

    // ── Trạng thái popup — 2026-09-26: khớp ĐÚNG quy trình Chứng từ bán hàng
    // (Sales/docs/ChungTuTraHangBan-Review.html, SalesOrderViewModel) — giống hệt PaymentViewModel:
    //   • Mở phiếu có sẵn → form KHÓA; bấm "Sửa" (chỉ khi chưa ghi sổ = Treo) mới nhập được.
    //   • "Cất" = Lưu + Ghi sổ ngay, xong form tự khóa lại, popup vẫn mở (2026-09-28, khớp Chứng từ
    //     bán hàng — đảo lại quyết định 2026-09-26 "Cất = chỉ lưu"). Áp dụng cả phiếu thu hàng loạt.
    //   • Nút "Ghi sổ / Bỏ ghi" dùng chung 1 nút toggle, chỉ bấm được khi form đang khóa, không hỏi lại.
    //   • "Xóa" chỉ khi chưa ghi sổ + form đang khóa, có hỏi Yes/No, xóa xong đóng popup.
    // "Draft" của phiếu thu = Treo (không còn khái niệm "Nháp").
    public bool IsConfirmed => CurrentReceipt is not null && CurrentReceipt.Status == "Confirmed";
    public bool IsEditable  => CurrentReceipt is null || (IsEditing && !IsConfirmed);
    private bool CanEdit    => CurrentReceipt is not null && !IsEditing && !IsConfirmed;
    public bool CanPrint    => CurrentReceipt is not null;
    private bool CanToggleConfirm => CurrentReceipt is not null && !IsEditing;
    public string UnpostButtonLabel => IsConfirmed ? "Bỏ ghi" : "Ghi sổ";
    public bool CanDelete   => CurrentReceipt is not null && !IsConfirmed && !IsEditing;

    public ObservableCollection<ReceiptEntryItem> Entries { get; } = new();

    public IReadOnlyList<ISearchableItem> Customers { get; private set; } = Array.Empty<ISearchableItem>();
    public IReadOnlyList<ISearchableItem> Employees { get; private set; } = Array.Empty<ISearchableItem>();

    public IReadOnlyList<ISearchableItem> AccountSettings { get; private set; } = Array.Empty<ISearchableItem>();

    private const string DefaultPaymentReason = "ThuKhac";

    // 2026-10-01 (khớp MISA): 4 lý do nộp. Phiếu cũ có lý do đã bỏ (ThuTienHang/ThuCongNo) thì thêm đúng
    // giá trị đó vào danh sách khi mở phiếu để ô vẫn hiện được (xem RefreshPaymentReasons).
    private static readonly string[] SelectablePaymentReasons =
    {
        "RutTienGuiVeNopQuy", "ThuHoanThueGTGT", "ThuHoanUng", DefaultPaymentReason,
    };

    public IReadOnlyList<string> PaymentReasons { get; private set; } = SelectablePaymentReasons;

    private void RefreshPaymentReasons(string? currentReason)
    {
        PaymentReasons = string.IsNullOrEmpty(currentReason) || SelectablePaymentReasons.Contains(currentReason)
            ? SelectablePaymentReasons
            : SelectablePaymentReasons.Append(currentReason).ToArray();
        OnPropertyChanged(nameof(PaymentReasons));
    }

    // Bước 3 MISA: chọn Lý do nộp thì ô nội dung bên cạnh tự điền nhãn lý do — chỉ khi ô đang trống hoặc
    // còn mang nhãn của lý do trước (người dùng chưa gõ nội dung riêng).
    partial void OnSelectedPaymentReasonChanged(string? oldValue, string newValue)
    {
        var current = ReasonDetail?.Trim() ?? "";
        if (current.Length == 0 || current == PaymentReasonDisplayConverter.Label(oldValue))
            ReasonDetail = PaymentReasonDisplayConverter.Label(newValue);
    }

    // Bước 4 MISA: "Diễn giải" của dòng hạch toán đi theo ô nội dung — chỉ với dòng còn trống hoặc đang
    // mang đúng nội dung cũ; dòng người dùng tự sửa thì giữ nguyên (giống PaymentViewModel).
    partial void OnReasonDetailChanged(string? oldValue, string? newValue)
    {
        var oldText = oldValue?.Trim() ?? "";
        var newText = newValue?.Trim() ?? "";
        foreach (var entry in Entries.Where(IsActiveEntry))
        {
            if (string.IsNullOrWhiteSpace(entry.Description) || entry.Description.Trim() == oldText)
                entry.Description = newText;
        }
    }

    // Form mở sẵn nhiều dòng trống để gõ, lưới trống hẳn như các popup chứng từ khác. Chỉ tự điền
    // (Diễn giải, TK Nợ, Đối tượng) cho dòng ĐẦU sau khi đã chọn Đối tượng (bước 4 MISA) và cho dòng
    // đã có số tiền.
    private bool IsActiveEntry(ReceiptEntryItem entry) =>
        entry.Amount != 0
        || (SelectedPartner is not null && Entries.Count > 0 && ReferenceEquals(Entries[0], entry));

    // Điền các ô còn trống của 1 dòng theo header; không ghi đè ô người dùng đã nhập.
    private void ApplyEntryDefaults(ReceiptEntryItem entry)
    {
        entry.SelectedDebitAccount  ??= FindAccountByCode(DefaultDebitAccountCode);
        entry.SelectedCreditAccount ??= FindAccountByCode(DefaultCreditAccountCode);
        if (string.IsNullOrWhiteSpace(entry.Description)) entry.Description = ReasonDetail?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(entry.SubjectCode)) entry.SubjectCode = SelectedPartner?.Code;
        if (string.IsNullOrWhiteSpace(entry.SubjectName)) entry.SubjectName = SelectedPartner?.Name;
    }

    private void AttachEntryHandlers(ReceiptEntryItem entry)
    {
        entry.PropertyChanged += (_, e) =>
        {
            // Gõ số tiền vào 1 dòng trống → lúc đó mới tự điền dòng ấy.
            if (e.PropertyName == nameof(ReceiptEntryItem.Amount) && entry.Amount != 0 && IsEditable)
                ApplyEntryDefaults(entry);
            // Xoá Số tiền của dòng gắn hóa đơn = bỏ hóa đơn đó khỏi Tham chiếu (dòng 0đ không gửi lên BE).
            if (e.PropertyName == nameof(ReceiptEntryItem.Amount) && entry.SalesOrderId.HasValue)
                RebuildReferenceOrders();
            RecalculateTotals();
        };
    }

    private List<ReceiptResponseDto> _receiptListCache = new();
    private int _currentIndex = -1;

    public ReceiptViewModel(
        IGetReceiptsUseCase      getReceipts,
        IGetReceiptByIdUseCase   getReceiptById,
        ICreateReceiptUseCase    createReceipt,
        IUpdateReceiptUseCase    updateReceipt,
        IDeleteReceiptUseCase    deleteReceipt,
        IConfirmReceiptUseCase   confirmReceipt,
        IUnconfirmReceiptUseCase unconfirmReceipt,
        IGetNextReceiptCodeUseCase getNextCode,
        IGetCustomersUseCase     getCustomers,
        IGetEmployeesUseCase     getEmployees,
        IGetAccountSettingsUseCase getAccountSettings,
        Func<EmployeeFormWindow> employeeFormWindowFactory,
        Func<ReceiptPrintWindow> printWindowFactory,
        IGetOutstandingSalesOrdersUseCase getOutstandingOrders,
        IGetSalesOrdersByIdsUseCase       getSalesOrdersByIds,
        IGetSalesOrderByIdUseCase         getSalesOrderById,
        Func<SalesOrderWindow>            salesOrderWindowFactory,
        Func<ReceiptSalesOrderPickerWindow> pickerWindowFactory,
        ILogger<ReceiptViewModel> logger)
    {
        _getReceipts               = getReceipts;
        _getReceiptById            = getReceiptById;
        _createReceipt             = createReceipt;
        _updateReceipt             = updateReceipt;
        _deleteReceipt             = deleteReceipt;
        _confirmReceipt            = confirmReceipt;
        _unconfirmReceipt          = unconfirmReceipt;
        _getNextCode               = getNextCode;
        _getCustomers              = getCustomers;
        _getEmployees              = getEmployees;
        _getAccountSettings        = getAccountSettings;
        _employeeFormWindowFactory = employeeFormWindowFactory;
        _printWindowFactory        = printWindowFactory;
        _getOutstandingOrders      = getOutstandingOrders;
        _getSalesOrdersByIds       = getSalesOrdersByIds;
        _getSalesOrderById         = getSalesOrderById;
        _salesOrderWindowFactory   = salesOrderWindowFactory;
        _pickerWindowFactory       = pickerWindowFactory;
        _logger                    = logger;

        Entries.CollectionChanged += (_, _) => RecalculateTotals();
    }

    // ── Init ──────────────────────────────────────────────────────────────

    public async Task LoadAsync(CancellationToken ct = default)
    {
        await LoadLookupsAsync(ct);
        await LoadReceiptsAsync(ct);
    }

    private async Task LoadLookupsAsync(CancellationToken ct)
    {
        try
        {
            var customers = await _getCustomers.ExecuteAsync(ct);
            var employees = await _getEmployees.ExecuteAsync(ct);
            var accountSettings = await _getAccountSettings.ExecuteAsync(ct);

            Customers = customers.Cast<ISearchableItem>().ToList().AsReadOnly();
            Employees = employees.Cast<ISearchableItem>().ToList().AsReadOnly();
            AccountSettings = accountSettings.Cast<ISearchableItem>().ToList().AsReadOnly();

            OnPropertyChanged(nameof(Customers));
            OnPropertyChanged(nameof(Employees));
            OnPropertyChanged(nameof(AccountSettings));

            PartnerItems = Customers.Concat(Employees).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not preload lookup data for ReceiptWindow");
        }
    }

    // ── Commands ──────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task LoadAsync2(CancellationToken ct = default)
        => await LoadReceiptsAsync(ct);

    private async Task LoadReceiptsAsync(CancellationToken ct)
    {
        IsBusy   = true;
        HasError = false;
        try
        {
            var list = await _getReceipts.ExecuteAsync(ct);
            // Phiếu thu hàng loạt (không có đối tượng ở header) có cửa sổ riêng — Trước/Sau ở đây chỉ
            // duyệt phiếu thu thường (BulkCustomerReceiptViewModel lọc chiều ngược lại).
            _receiptListCache = list.Where(r => r.PartnerType is not null).ToList();
            ReceiptList       = _receiptListCache;

            if (_receiptListCache.Count > 0)
            {
                _currentIndex  = 0;
                CurrentReceipt = _receiptListCache[0];
                PopulateFormFromCurrent();
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load receipts");
            HasError     = true;
            ErrorMessage = $"Không thể tải danh sách phiếu thu: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task AddNewAsync(CancellationToken ct = default)
    {
        CurrentReceipt        = null;
        _currentIndex         = -1;
        IsEditing             = true;
        ClearForm();
        for (var i = 0; i < InitialEmptyLineCount; i++) AddEntry();

        // Số chứng từ tự sinh dạng PT{5 số} — khớp GetNextSalesOrderCodeUseCase; ClearForm() đã set
        // placeholder tĩnh, ở đây gọi BE lấy số thật ngay khi mở form Thêm mới. Giữ nguyên placeholder
        // nếu gọi lỗi (offline...) thay vì chặn user nhập tay.
        try
        {
            DocumentNumber = await _getNextCode.ExecuteAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not fetch next receipt code, keeping placeholder");
        }
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Edit()
    {
        IsEditing = true;
        // PopulateFormFromCurrent (đã chạy trước đó) chỉ nạp đúng số dòng THẬT — thêm dòng trống để
        // gõ thêm ngay, không phải tự bấm "+ Thêm dòng" nhiều lần (mirror SalesOrderViewModel.Edit).
        for (var i = 0; i < InitialEmptyLineCount; i++) AddEntry();
    }

    // "💾 Cất" = lưu + Ghi sổ ngay (xem comment trạng thái popup ở trên).
    [RelayCommand(CanExecute = nameof(IsEditable))]
    private async Task SaveAsync(CancellationToken ct = default)
    {
        HasError     = false;
        ErrorMessage = string.Empty;

        if (SelectedPartner is null)
        {
            HasError     = true;
            ErrorMessage = "Vui lòng chọn đối tượng.";
            return;
        }

        // Lọc dòng trống (Amount = 0 — chưa gõ tới, còn nguyên từ InitialEmptyLineCount) trước khi
        // validate/gửi BE, khớp SalesOrderViewModel (Lines.Where(l => l.ProductId > 0)).
        if (!Entries.Any(e => e.Amount != 0))
        {
            HasError     = true;
            ErrorMessage = "Vui lòng nhập ít nhất một dòng hạch toán.";
            return;
        }

        // Người dùng có thể đã xoá TK — báo ngay tại đây thay vì để BE từ chối.
        if (Entries.Any(e => e.Amount != 0 && (e.SelectedDebitAccount is null || e.SelectedCreditAccount is null)))
        {
            HasError     = true;
            ErrorMessage = "Vui lòng chọn TK Nợ và TK Có cho mọi dòng có số tiền.";
            return;
        }

        IsBusy = true;
        try
        {
            ReceiptResponseDto result;
            if (CurrentReceipt is null)
            {
                // Create
                var request = BuildCreateRequest();
                result = await _createReceipt.ExecuteAsync(request, ct);
                _logger.LogInformation("Receipt created: {DocumentNumber}", result.DocumentNumber);
            }
            else
            {
                // Update
                var request = BuildUpdateRequest();
                result = await _updateReceipt.ExecuteAsync(CurrentReceipt.Id, request, ct);
                _logger.LogInformation("Receipt updated: {Id}", result.Id);
            }

            // 2026-09-28: Cất = Lưu + Ghi sổ ngay (khớp Chứng từ bán hàng / Phiếu chi) — đảo lại quyết
            // định 2026-09-26 "Cất = chỉ lưu". Create/Update của BE để phiếu ở Draft (= Treo) nên
            // phải gọi Confirm riêng. Ghi sổ lỗi thì phiếu vẫn đã lưu ở Treo, báo lỗi để bấm lại.
            string? confirmError = null;
            try
            {
                result = await _confirmReceipt.ExecuteAsync(result.Id, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Receipt {Id} saved but confirm failed", result.Id);
                confirmError = $"Đã lưu phiếu (Treo) nhưng ghi sổ thất bại: {ex.Message}";
            }

            await LoadReceiptsAsync(ct);
            NavigateToReceipt(result.Id);

            // Cất xong khóa form lại, GIỮ popup mở (khớp Chứng từ bán hàng).
            IsEditing = false;
            // Load*Async reset HasError — gán lỗi Ghi sổ SAU khi nạp lại để banner không bị xóa.
            if (confirmError is not null)
            {
                HasError     = true;
                ErrorMessage = confirmError;
            }
            ReceiptSaved?.Invoke();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save receipt");
            HasError     = true;
            ErrorMessage = ex.Message;
        }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync(CancellationToken ct = default)
    {
        if (CurrentReceipt is null) return;

        // Khớp Chứng từ bán hàng: Xóa có hỏi Yes/No, xóa xong đóng popup.
        var confirm = MessageBox.Show(
            $"Bạn có chắc muốn xóa chứng từ '{CurrentReceipt.DocumentNumber}'?",
            "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        IsBusy = true;
        try
        {
            await _deleteReceipt.ExecuteAsync(CurrentReceipt.Id, ct);
            _logger.LogInformation("Receipt deleted: {Id}", CurrentReceipt.Id);
            ReceiptSaved?.Invoke();
            RequestClose?.Invoke();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete receipt");
            HasError     = true;
            ErrorMessage = ex.Message;
        }
        finally { IsBusy = false; }
    }

    // "↩️ Bỏ ghi / 📗 Ghi sổ" — 1 nút toggle, mỗi chiều 1 lần bấm, KHÔNG hỏi xác nhận (khớp Chứng từ
    // bán hàng — trước đây Bỏ ghi phiếu thu có hỏi Yes/No). Bỏ ghi: BE UnconfirmReceiptUseCase tự xóa
    // bút toán quỹ đã post, phiếu về Treo, form vẫn khóa — phải bấm "Sửa" mới nhập được.
    [RelayCommand(CanExecute = nameof(CanToggleConfirm))]
    private async Task ToggleConfirmAsync(CancellationToken ct = default)
    {
        if (CurrentReceipt is null) return;

        IsBusy = true;
        try
        {
            var result = IsConfirmed
                ? await _unconfirmReceipt.ExecuteAsync(CurrentReceipt.Id, ct)
                : await _confirmReceipt.ExecuteAsync(CurrentReceipt.Id, ct);
            _logger.LogInformation("Receipt {Id} toggled confirm — new status {Status}", result.Id, result.Status);
            await LoadReceiptsAsync(ct);
            NavigateToReceipt(result.Id);
            ReceiptSaved?.Invoke();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to toggle confirm for receipt");
            MessageBox.Show(ex.Message, "Thao tác thất bại", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { IsBusy = false; }
    }

    [RelayCommand(CanExecute = nameof(CanNavigatePrev))]
    private void NavigatePrev()
    {
        if (_receiptListCache.Count == 0 || _currentIndex <= 0) return;
        _currentIndex--;
        IsEditing      = false;
        CurrentReceipt = _receiptListCache[_currentIndex];
        PopulateFormFromCurrent();
    }

    [RelayCommand(CanExecute = nameof(CanNavigateNext))]
    private void NavigateNext()
    {
        if (_receiptListCache.Count == 0 || _currentIndex >= _receiptListCache.Count - 1) return;
        _currentIndex++;
        IsEditing      = false;
        CurrentReceipt = _receiptListCache[_currentIndex];
        PopulateFormFromCurrent();
    }

    // Theo kế toán (khớp MISA): TK Nợ 1111 / TK Có 1388, đổi tay được. Danh mục chưa có mã đó (DB chưa
    // chạy migration AddReceiptDefaultCreditAccount1388) thì ô để trống.
    private const string DefaultDebitAccountCode  = "1111";
    private const string DefaultCreditAccountCode = "1388";
    // Dòng thu tiền theo hóa đơn bán hàng ghi Có 131 (Phải thu của khách hàng) — giống phiếu thu
    // hàng loạt; danh mục chưa có 131 thì rơi về TK Có mặc định.
    private const string ReceivableAccountCode    = "131";

    private ISearchableItem? FindAccountByCode(string code) =>
        AccountSettings.FirstOrDefault(a => string.Equals(a.Code, code, StringComparison.OrdinalIgnoreCase));

    [RelayCommand]
    private void AddEntry()
    {
        // Chỉ dòng đầu được điền sẵn (sau khi chọn Đối tượng); dòng trống phía sau tự điền khi gõ số
        // tiền (xem AttachEntryHandlers / ApplyEntryDefaults).
        var entry = new ReceiptEntryItem();
        AttachEntryHandlers(entry);
        Entries.Add(entry);
        if (IsActiveEntry(entry)) ApplyEntryDefaults(entry);
    }

    [RelayCommand]
    private void RemoveEntry(ReceiptEntryItem entry)
    {
        Entries.Remove(entry);
        if (entry.SalesOrderId.HasValue) RebuildReferenceOrders();
        RecalculateTotals();
    }

    // ── Tham chiếu — hóa đơn bán hàng ─────────────────────────────────────

    // "…" cạnh Tham chiếu: hóa đơn còn nợ của khách đang chọn → tick → mỗi hóa đơn 1 dòng hạch toán
    // (Có 131, Số tiền = số còn nợ, sửa tay được). BE kiểm lại đúng khách + không thu quá số còn nợ.
    [RelayCommand(CanExecute = nameof(CanPickReference))]
    private async Task PickReferenceOrdersAsync(CancellationToken ct = default)
    {
        if (SelectedPartner is not Customer customer) return;

        HasError = false;
        List<OutstandingSalesOrderDto> orders;
        IsBusy = true;
        try
        {
            orders = (await _getOutstandingOrders.ExecuteForCustomerAsync(customer.Id, ct)).ToList();

            // Phiếu đang sửa: BE trả số còn nợ ĐÃ trừ phần chính phiếu này thu → cộng lại; hóa đơn đã
            // được phiếu này thu đủ (không còn trong danh sách còn nợ) thì nạp lại theo id.
            var savedLinked = (CurrentReceipt?.Entries ?? new List<ReceiptEntryDto>())
                .Where(e => e.SalesOrderId.HasValue)
                .GroupBy(e => e.SalesOrderId!.Value)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
            var missingIds = savedLinked.Keys.Where(id => orders.All(o => o.SalesOrderId != id)).ToList();
            if (missingIds.Count > 0)
                orders.AddRange((await _getSalesOrdersByIds.ExecuteAsync(missingIds, ct))
                    .Where(o => o.CustomerId == customer.Id));
            foreach (var order in orders)
                if (savedLinked.TryGetValue(order.SalesOrderId, out var own)) order.RemainingAmount += own;
            orders = orders.OrderBy(o => o.AccountingDate).ThenBy(o => o.DocumentNumber).ToList();
        }
        catch (OperationCanceledException) { return; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load outstanding sales orders of customer {Id}", customer.Id);
            HasError     = true;
            ErrorMessage = $"Không tải được danh sách chứng từ bán hàng: {ex.Message}";
            return;
        }
        finally { IsBusy = false; }

        var linkedIds = ReferenceOrders.Select(r => r.SalesOrderId).ToHashSet();
        var window = _pickerWindowFactory();
        window.Owner = PopupOwner;
        window.ViewModel.Initialize(customer.Name, orders, linkedIds);
        if (window.ShowDialog() != true) return;

        ApplyReferenceSelection(window.ViewModel.SelectedItems);
    }

    private void ApplyReferenceSelection(IReadOnlyList<OutstandingSalesOrderCheckItem> selected)
    {
        var selectedIds = selected.Select(s => s.SalesOrderId).ToHashSet();

        // Hóa đơn bị bỏ tick → bỏ luôn dòng hạch toán của nó.
        foreach (var entry in Entries.Where(e => e.SalesOrderId.HasValue && !selectedIds.Contains(e.SalesOrderId.Value)).ToList())
            Entries.Remove(entry);

        // Hóa đơn mới tick → điền vào dòng trống đầu tiên (hết dòng trống thì thêm dòng). Hóa đơn đã có
        // dòng thì giữ nguyên số tiền người dùng đã sửa.
        var creditAccount = FindAccountByCode(ReceivableAccountCode) ?? FindAccountByCode(DefaultCreditAccountCode);
        foreach (var order in selected)
        {
            var existing = Entries.FirstOrDefault(e => e.SalesOrderId == order.SalesOrderId);
            if (existing is not null)
            {
                if (existing.Amount == 0) existing.Amount = order.RemainingAmount;
                continue;
            }

            var entry = Entries.FirstOrDefault(e => e.Amount == 0 && e.SalesOrderId is null);
            if (entry is null)
            {
                AddEntry();
                entry = Entries[^1];
            }
            entry.SalesOrderId             = order.SalesOrderId;
            entry.SalesOrderDocumentNumber = order.DocumentNumber;
            entry.Description              = $"Thu tiền hóa đơn {order.DocumentNumber}";
            entry.SelectedCreditAccount    = creditAccount;
            entry.Amount                   = order.RemainingAmount;   // kích ApplyEntryDefaults: TK Nợ, Đối tượng
        }

        RebuildReferenceOrders();
        RecalculateTotals();
    }

    // Dựng lại link Tham chiếu từ các dòng hạch toán; đồng bộ chuỗi Reference gửi lên BE (để màn Quỹ /
    // bản in vẫn thấy "BH00005, BH00007").
    private void RebuildReferenceOrders()
    {
        var links = Entries
            .Where(e => e.SalesOrderId.HasValue && e.Amount != 0)
            .GroupBy(e => e.SalesOrderId!.Value)
            .Select(g => new ReceiptReferenceLink(g.Key, g.First().SalesOrderDocumentNumber ?? $"#{g.Key}"))
            .ToList();

        ReferenceOrders.Clear();
        foreach (var link in links) ReferenceOrders.Add(link);
        HasReferenceOrders = links.Count > 0;

        if (links.Count > 0)
        {
            _generatedReference = string.Join(", ", links.Select(l => l.DocumentNumber));
            Reference           = _generatedReference;
        }
        else if (_generatedReference is not null)
        {
            if (Reference == _generatedReference) Reference = null;
            _generatedReference = null;
        }
    }

    // Bấm 1 số BH ở Tham chiếu → mở lại đúng hóa đơn gốc, chỉ xem (giống BulkCustomerReceiptViewModel).
    [RelayCommand]
    private async Task OpenSalesOrderAsync(int salesOrderId, CancellationToken ct = default)
    {
        try
        {
            var order = await _getSalesOrderById.ExecuteAsync(salesOrderId, ct);
            if (order is null)
            {
                MessageBox.Show("Không tìm thấy chứng từ bán hàng này (có thể đã bị xóa).", "Không tìm thấy",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var window = _salesOrderWindowFactory();
            window.Owner = PopupOwner;
            window.Initialize(order, isReadOnly: true);
            window.ShowDialog();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not open sales order {Id} from receipt Tham chiếu link", salesOrderId);
            MessageBox.Show(ex.Message, "Không thể mở chứng từ", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand]
    private async Task CancelAsync(CancellationToken ct = default)
    {
        IsEditing = false;
        HasError  = false;
        await LoadReceiptsAsync(ct);
    }

    [RelayCommand(CanExecute = nameof(CanPrint))]
    private void Print()
    {
        if (CurrentReceipt is null) return;

        // "Lý do nộp" in nội dung chi tiết người dùng gõ (vd "nhập quỹ"); trống thì lấy nhãn lý do.
        var reasonText = string.IsNullOrWhiteSpace(CurrentReceipt.ReasonDetail)
            ? PaymentReasonDisplayConverter.Label(CurrentReceipt.PaymentReason)
            : CurrentReceipt.ReasonDetail.Trim();
        var window = _printWindowFactory();
        window.Initialize(CurrentReceipt, reasonText);
        window.ShowDialog();
    }

    [RelayCommand]
    private async Task AddCollectorEmployeeAsync(CancellationToken ct = default)
    {
        var before = Employees.Select(e => e.Id).ToHashSet();
        var window = _employeeFormWindowFactory();
        window.Initialize(null);
        if (window.ShowDialog() != true) return;
        try
        {
            var employees = await _getEmployees.ExecuteAsync(ct);
            Employees = employees.Cast<ISearchableItem>().ToList().AsReadOnly();
            OnPropertyChanged(nameof(Employees));
            var newItem = Employees.FirstOrDefault(e => !before.Contains(e.Id));
            if (newItem is not null) SelectedCollectorEmployee = newItem;
        }
        catch (Exception ex) { _logger.LogWarning(ex, "Could not reload employees after add"); }
    }

    // ── Partial property change hooks ─────────────────────────────────────

    partial void OnSelectedPartnerChanged(ISearchableItem? value)
    {
        OnPropertyChanged(nameof(IsCustomerPartner));
        PickReferenceOrdersCommand.NotifyCanExecuteChanged();

        // Đổi đối tượng → hóa đơn đã gắn là của khách cũ, gỡ hết (BE cũng chặn nếu lọt).
        if (!_isPopulating && Entries.Any(e => e.SalesOrderId.HasValue))
        {
            foreach (var entry in Entries.Where(e => e.SalesOrderId.HasValue).ToList())
                Entries.Remove(entry);
            RebuildReferenceOrders();
        }

        if (value is null) return;

        PayerName = value.Name;

        // Chỉ Khách hàng có Địa chỉ; Nhân viên thì giữ nguyên ô.
        if (value is DesktopLamour.Features.HomePage.Customers.Domain.Models.Customer customer)
            Address = customer.Address;

        // Khớp MISA — đổi "Đối tượng" ở header đồng bộ "Đối tượng"/"Tên đối tượng" xuống mọi dòng.
        foreach (var entry in Entries.Where(IsActiveEntry))
        {
            entry.SubjectCode = value.Code;
            entry.SubjectName = value.Name;
            ApplyEntryDefaults(entry);
        }
    }

    // Loại đối tượng suy ra từ kiểu runtime của object đã chọn (không có combo "chọn loại" riêng).
    private static string ResolvePartnerType(ISearchableItem partner) =>
        partner is DesktopLamour.Features.HomePage.Employees.Domain.Models.Employee ? "Employee" : "Customer";

    // ── Helpers ───────────────────────────────────────────────────────────

    private void ClearForm()
    {
        SelectedPartner           = null;
        PayerName                 = string.Empty;
        Address                   = null;
        RefreshPaymentReasons(DefaultPaymentReason);
        SelectedPaymentReason     = DefaultPaymentReason;
        ReasonDetail              = PaymentReasonDisplayConverter.Label(DefaultPaymentReason);
        SelectedCollectorEmployee = null;
        Attachment                = null;
        Reference                 = null;
        _generatedReference       = null;
        ReferenceOrders.Clear();
        HasReferenceOrders        = false;
        AccountingDate            = DateTime.Today;
        DocumentDate              = DateTime.Today;
        DocumentNumber            = "PT00067";
        Entries.Clear();
        RecalculateTotals();
    }

    private void PopulateFormFromCurrent()
    {
        if (CurrentReceipt is null) return;

        _isPopulating             = true;
        try
        {
            SelectedPartner       = CurrentReceipt.PartnerType == "Employee"
                ? Employees.FirstOrDefault(e => e.Id == CurrentReceipt.PartnerId)
                : Customers.FirstOrDefault(c => c.Id == CurrentReceipt.PartnerId);
        }
        finally { _isPopulating = false; }
        // Gán SAU SelectedPartner: OnSelectedPartnerChanged tự điền Người nộp/Địa chỉ theo danh mục, còn
        // phiếu đã lưu phải hiện đúng giá trị đã lưu.
        PayerName                 = CurrentReceipt.PayerName;
        Address                   = CurrentReceipt.Address;
        // Phải nạp danh sách TRƯỚC khi gán SelectedItem, không thì lý do cũ (ThuTienHang...) bị ComboBox
        // ghi đè về null vì không có trong ItemsSource.
        RefreshPaymentReasons(CurrentReceipt.PaymentReason);
        SelectedPaymentReason     = CurrentReceipt.PaymentReason;
        ReasonDetail              = CurrentReceipt.ReasonDetail;
        SelectedCollectorEmployee = Employees.FirstOrDefault(e => e.Id == CurrentReceipt.CollectorEmployeeId);
        Attachment                = CurrentReceipt.Attachment;
        Reference                 = CurrentReceipt.Reference;
        AccountingDate            = CurrentReceipt.AccountingDate.ToLocalTime();
        DocumentDate              = CurrentReceipt.DocumentDate.ToLocalTime();
        DocumentNumber            = CurrentReceipt.DocumentNumber;

        Entries.Clear();
        foreach (var e in CurrentReceipt.Entries)
        {
            var item = new ReceiptEntryItem
            {
                Description   = e.Description,
                SelectedDebitAccount  = AccountSettings.FirstOrDefault(a => a.Id == e.DebitAccountId),
                SelectedCreditAccount = AccountSettings.FirstOrDefault(a => a.Id == e.CreditAccountId),
                Amount        = e.Amount,
                SubjectCode   = e.SubjectCode,
                SubjectName   = e.SubjectName,
                BankAccount   = e.BankAccount,
                SalesOrderId  = e.SalesOrderId,
                SalesOrderDocumentNumber = e.SalesOrderDocumentNumber,
            };
            AttachEntryHandlers(item);
            Entries.Add(item);
        }

        // Phiếu đã lưu có hóa đơn gắn → Tham chiếu hiện link. Reference đã lưu chính là chuỗi do bộ chọn
        // ghi ra, nên coi như "generated" để bỏ hết hóa đơn thì ô được xoá theo.
        _generatedReference = null;
        RebuildReferenceOrders();

        RecalculateTotals();
    }

    private void RecalculateTotals()
    {
        TotalAmount   = Entries.Sum(e => e.Amount);
        // Đếm dòng THẬT (đã nhập Amount) — không tính dòng trống hiện sẵn để gõ.
        EntrySummary  = $"Số dòng = {Entries.Count(e => e.Amount != 0)}";
    }

    private CreateReceiptRequestDto BuildCreateRequest() => new()
    {
        PartnerType         = ResolvePartnerType(SelectedPartner!),
        PartnerId           = SelectedPartner!.Id,
        PayerName           = PayerName.Trim(),
        Address             = string.IsNullOrWhiteSpace(Address)         ? null : Address.Trim(),
        PaymentReason       = SelectedPaymentReason,
        ReasonDetail        = string.IsNullOrWhiteSpace(ReasonDetail)    ? null : ReasonDetail.Trim(),
        CollectorEmployeeId = SelectedCollectorEmployee?.Id,
        Attachment          = string.IsNullOrWhiteSpace(Attachment)      ? null : Attachment.Trim(),
        Reference           = string.IsNullOrWhiteSpace(Reference)       ? null : Reference.Trim(),
        AccountingDate      = DateTime.SpecifyKind(AccountingDate.Date, DateTimeKind.Unspecified),
        DocumentDate        = DateTime.SpecifyKind(DocumentDate.Date,    DateTimeKind.Unspecified),
        DocumentNumber      = DocumentNumber.Trim(),
        // Bỏ dòng trống (Amount = 0) — xem ghi chú ở InitialEmptyLineCount/SaveAsync.
        Entries             = Entries.Where(e => e.Amount != 0).Select(ToEntryDto).ToList(),
    };

    private UpdateReceiptRequestDto BuildUpdateRequest() => new()
    {
        PartnerType         = ResolvePartnerType(SelectedPartner!),
        PartnerId           = SelectedPartner!.Id,
        PayerName           = PayerName.Trim(),
        Address             = string.IsNullOrWhiteSpace(Address)         ? null : Address.Trim(),
        PaymentReason       = SelectedPaymentReason,
        ReasonDetail        = string.IsNullOrWhiteSpace(ReasonDetail)    ? null : ReasonDetail.Trim(),
        CollectorEmployeeId = SelectedCollectorEmployee?.Id,
        Attachment          = string.IsNullOrWhiteSpace(Attachment)      ? null : Attachment.Trim(),
        Reference           = string.IsNullOrWhiteSpace(Reference)       ? null : Reference.Trim(),
        AccountingDate      = DateTime.SpecifyKind(AccountingDate.Date, DateTimeKind.Unspecified),
        DocumentDate        = DateTime.SpecifyKind(DocumentDate.Date,    DateTimeKind.Unspecified),
        DocumentNumber      = DocumentNumber.Trim(),
        // Bỏ dòng trống (Amount = 0) — xem ghi chú ở InitialEmptyLineCount/SaveAsync.
        Entries             = Entries.Where(e => e.Amount != 0).Select(ToEntryDto).ToList(),
    };

    private static ReceiptEntryDto ToEntryDto(ReceiptEntryItem item) => new()
    {
        Description   = item.Description,
        DebitAccountId  = item.SelectedDebitAccount?.Id ?? 0,
        CreditAccountId = item.SelectedCreditAccount?.Id ?? 0,
        Amount        = item.Amount,
        SubjectCode   = item.SubjectCode,
        SubjectName   = item.SubjectName,
        BankAccount   = item.BankAccount,
        SalesOrderId  = item.SalesOrderId,
    };

    private void NavigateToReceipt(int id)
    {
        var idx = _receiptListCache.FindIndex(r => r.Id == id);
        if (idx >= 0)
        {
            _currentIndex  = idx;
            CurrentReceipt = _receiptListCache[idx];
            PopulateFormFromCurrent();
        }
    }

    // Mở màn "Xem" 1 phiếu thu cụ thể từ nơi khác (VD: double-click 1 dòng trên "Sổ Kế Toán Chi
    // Tiết Quỹ Tiền Mặt") — chỉ có DocumentNumber (CashLedgerEntryDto không mang ReceiptId), nên
    // tìm theo DocumentNumber thay vì Id trong _receiptListCache đã LoadAsync sẵn. Gọi SAU khi
    // ReceiptWindow.OnContentRendered đã LoadAsync — xem ReceiptWindow.InitialDocumentNumber.
    public void NavigateToReceiptByDocumentNumber(string documentNumber)
    {
        var idx = _receiptListCache.FindIndex(r => r.DocumentNumber == documentNumber);
        if (idx >= 0)
        {
            _currentIndex  = idx;
            CurrentReceipt = _receiptListCache[idx];
            PopulateFormFromCurrent();
        }
    }
}

// 1 link "Tham chiếu" trên Phiếu thu: hóa đơn bán hàng đang gắn (id để mở lại, số để hiện).
public sealed record ReceiptReferenceLink(int SalesOrderId, string DocumentNumber);
