// Copyright © 2026 DesktopLamour. All rights reserved.
using System.IO;
using DesktopLamour.Features.HomePage.Warehouse.Data.Services.Dtos;

namespace DesktopLamour.Features.HomePage.Warehouse.Data.Services;

public interface IWarehouseReceiptService
{
    Task<IEnumerable<WarehouseReceiptResponseDto>> GetAllAsync(CancellationToken ct = default);
    Task<WarehouseReceiptResponseDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<WarehouseReceiptResponseDto> CreateAsync(CreateWarehouseReceiptRequestDto request, CancellationToken ct = default);
    Task<WarehouseReceiptResponseDto> ConfirmAsync(int id, CancellationToken ct = default);
    Task<WarehouseReceiptResponseDto> UpdateAsync(int id, UpdateWarehouseReceiptRequestDto request, CancellationToken ct = default);
    Task<WarehouseReceiptResponseDto> UnconfirmAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<string?> GetNextNumberAsync(CancellationToken ct = default);
    Task<OpeningStockImportResultDto> ImportOpeningStockAsync(
        Stream fileStream, string fileName, DateTime cutoffDate, bool apply, CancellationToken ct = default);
}
