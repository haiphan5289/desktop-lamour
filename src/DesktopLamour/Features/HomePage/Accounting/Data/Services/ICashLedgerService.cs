// Copyright © 2026 DesktopLamour. All rights reserved.
using DesktopLamour.Features.HomePage.Accounting.Data.Services.Dtos;
using DesktopLamour.Features.HomePage.Accounting.Domain.Models;

namespace DesktopLamour.Features.HomePage.Accounting.Data.Services;

public interface ICashLedgerService
{
    Task<CashLedgerResponseDto> GetCashLedgerAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken ct = default);

    // Báo cáo "Sổ kế toán chi tiết quỹ tiền mặt".
    Task<CashLedgerDetailReportDto> GetDetailReportAsync(
        CashLedgerReportFilter filter,
        CancellationToken ct = default);

    // 2026-12-26 — số tồn quỹ tiền mặt ban đầu (nút "Số dư ban đầu" trên màn Quỹ).
    Task<CashInitialBalanceDto> GetInitialBalanceAsync(CancellationToken ct = default);
    Task<CashInitialBalanceDto> UpdateInitialBalanceAsync(decimal amount, DateOnly cutoffDate, CancellationToken ct = default);
}
