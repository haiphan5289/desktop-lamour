// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Text.Json.Serialization;

namespace DesktopLamour.Features.HomePage.Accounting.Data.Services.Dtos;

// 2026-12-26 — "Số tồn quỹ tiền mặt ban đầu" (TK 111). GET/PUT /api/v1/accounting/cash-initial-balance.
public sealed class CashInitialBalanceDto
{
    [JsonPropertyName("amount")]      public decimal   Amount     { get; set; }
    // Số tồn tính đến HẾT ngày này (ngày chốt sổ MISA). null = chưa nhập ngày chốt.
    [JsonPropertyName("cutoff_date")] public DateOnly? CutoffDate { get; set; }
    // null = chưa ai nhập, BE đang dùng số mặc định cũ.
    [JsonPropertyName("updated_at")] public DateTime? UpdatedAt { get; set; }
}

public sealed class UpdateCashInitialBalanceRequestDto
{
    [JsonPropertyName("amount")]      public decimal  Amount     { get; set; }
    [JsonPropertyName("cutoff_date")] public DateOnly CutoffDate { get; set; }
}
