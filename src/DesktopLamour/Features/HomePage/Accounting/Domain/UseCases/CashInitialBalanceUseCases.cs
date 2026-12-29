// Copyright © 2026 DesktopLamour. All rights reserved.
using DesktopLamour.Features.HomePage.Accounting.Data.Services;
using DesktopLamour.Features.HomePage.Accounting.Data.Services.Dtos;

namespace DesktopLamour.Features.HomePage.Accounting.Domain.UseCases;

public sealed class GetCashInitialBalanceUseCase : IGetCashInitialBalanceUseCase
{
    private readonly ICashLedgerService _service;
    public GetCashInitialBalanceUseCase(ICashLedgerService service) => _service = service;

    public Task<CashInitialBalanceDto> ExecuteAsync(CancellationToken ct = default)
        => _service.GetInitialBalanceAsync(ct);
}

public sealed class UpdateCashInitialBalanceUseCase : IUpdateCashInitialBalanceUseCase
{
    private readonly ICashLedgerService _service;
    public UpdateCashInitialBalanceUseCase(ICashLedgerService service) => _service = service;

    public Task<CashInitialBalanceDto> ExecuteAsync(decimal amount, DateOnly cutoffDate, CancellationToken ct = default)
        => _service.UpdateInitialBalanceAsync(amount, cutoffDate, ct);
}
