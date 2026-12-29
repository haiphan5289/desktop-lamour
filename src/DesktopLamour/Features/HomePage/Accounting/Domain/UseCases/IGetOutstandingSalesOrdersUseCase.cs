// Copyright © 2026 DesktopLamour. All rights reserved.
using DesktopLamour.Features.HomePage.Accounting.Data.Services.Dtos;

namespace DesktopLamour.Features.HomePage.Accounting.Domain.UseCases;

public interface IGetOutstandingSalesOrdersUseCase
{
    Task<IEnumerable<OutstandingSalesOrderDto>> ExecuteAsync(
        DateOnly fromDate, DateOnly toDate, int? employeeId = null, CancellationToken ct = default);

    // "Tham chiếu" của Phiếu thu thường — hóa đơn còn nợ của đúng 1 khách hàng, không lọc ngày.
    Task<IEnumerable<OutstandingSalesOrderDto>> ExecuteForCustomerAsync(int customerId, CancellationToken ct = default);
}
