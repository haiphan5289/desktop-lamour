// Copyright © 2026 DesktopLamour. All rights reserved.
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopLamour.Core.ViewModels;
using DesktopLamour.Features.HomePage.Accounting.Domain.UseCases;
using Microsoft.Extensions.Logging;

namespace DesktopLamour.Features.HomePage.Accounting.ViewModels;

// 2026-12-26 — hộp "Số dư ban đầu" mở từ màn Quỹ: nhập 1 lần số tồn quỹ tiền mặt (TK 111) chốt sổ từ
// MISA chuyển sang + Ngày chốt sổ (trước đây gõ cứng 129.501.061 trong BE, không có ngày). Phiếu trong
// app có ngày <= ngày chốt vẫn hiện nhưng không cộng vào tồn. Sửa được bất cứ lúc nào.
public partial class CashInitialBalanceViewModel : ViewModelBase
{
    private readonly IGetCashInitialBalanceUseCase    _getBalance;
    private readonly IUpdateCashInitialBalanceUseCase _updateBalance;
    private readonly ILogger<CashInitialBalanceViewModel> _logger;

    [ObservableProperty] private bool   _isLoading;
    [ObservableProperty] private bool?   _dialogResult;   // null = hộp đang mở; phải khác false mặc định, nếu không "Hủy bỏ" gán false không bắn PropertyChanged → hộp không đóng
    [ObservableProperty] private bool   _hasError;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private decimal _amount;
    [ObservableProperty] private DateTime? _cutoffDate;
    [ObservableProperty] private string _updatedAtText = string.Empty;
    [ObservableProperty] private bool   _isLoaded;

    public CashInitialBalanceViewModel(
        IGetCashInitialBalanceUseCase    getBalance,
        IUpdateCashInitialBalanceUseCase updateBalance,
        ILogger<CashInitialBalanceViewModel> logger)
    {
        _getBalance    = getBalance;
        _updateBalance = updateBalance;
        _logger        = logger;
    }

    [RelayCommand]
    private async Task LoadAsync(CancellationToken ct = default)
    {
        IsLoading = true;
        HasError  = false;
        try
        {
            var dto = await _getBalance.ExecuteAsync(ct);
            Amount        = dto.Amount;
            CutoffDate    = dto.CutoffDate?.ToDateTime(TimeOnly.MinValue);
            UpdatedAtText = DescribeUpdatedAt(dto.UpdatedAt);
            IsLoaded      = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load cash initial balance");
            HasError     = true;
            ErrorMessage = $"Không tải được số dư ban đầu: {ex.Message}";
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct = default)
    {
        HasError = false;
        if (!IsLoaded)
        {
            HasError = true; ErrorMessage = "Chưa tải được số dư hiện tại, vui lòng đóng và mở lại."; return;
        }
        // AppCurrencyField chỉ nhận chữ số → Amount luôn là số nguyên không âm; để trống = 0.
        var amount = Amount;
        if (CutoffDate is not { } cutoff)
        {
            HasError = true; ErrorMessage = "Vui lòng chọn Ngày chốt sổ (ngày của số tồn chuyển từ MISA)."; return;
        }
        if (cutoff.Date > DateTime.Today)
        {
            HasError = true; ErrorMessage = "Ngày chốt sổ không được sau ngày hôm nay."; return;
        }

        IsLoading = true;
        try
        {
            await _updateBalance.ExecuteAsync(amount, DateOnly.FromDateTime(cutoff), ct);
            DialogResult = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save cash initial balance");
            HasError     = true;
            ErrorMessage = $"Lưu thất bại: {ex.Message}";
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void Cancel() => DialogResult = false;

    private static string DescribeUpdatedAt(DateTime? updatedAt) => updatedAt is { } at
        ? $"Sửa lần cuối: {DateTime.SpecifyKind(at, DateTimeKind.Utc).ToLocalTime():dd/MM/yyyy HH:mm}"
        : "Chưa nhập lần nào — đang dùng số mặc định có sẵn.";
}
