// Copyright © 2026 DesktopLamour. All rights reserved.
using DesktopLamour.Features.HomePage.Accounting.Data.Services.Dtos;

namespace DesktopLamour.Features.HomePage.Accounting.Domain.UseCases;

public interface IGetCashInitialBalanceUseCase
{
    Task<CashInitialBalanceDto> ExecuteAsync(CancellationToken ct = default);
}

public interface IUpdateCashInitialBalanceUseCase
{
    Task<CashInitialBalanceDto> ExecuteAsync(decimal amount, DateOnly cutoffDate, CancellationToken ct = default);
}
