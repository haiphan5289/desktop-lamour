// Copyright © 2026 DesktopLamour. All rights reserved.
using DesktopLamour.Features.HomePage.Sales.Data.Services.Dtos;

namespace DesktopLamour.Features.HomePage.Sales.Domain.Models;

public class SalesOrderReportLineItem
{
    public int      OrderId        { get; init; }
    public string   DocumentNumber { get; init; } = "";
    public DateTime AccountingDate { get; init; }
    public DateTime DocumentDate   { get; init; }
    public string?  Description    { get; init; }
    public string   CustomerCode   { get; init; } = "";
    public string   CustomerName   { get; init; } = "";
    public string   ProductCode    { get; init; } = "";
    public string   ProductName    { get; init; } = "";
    public string   Unit           { get; init; } = "";
    public string?  Category       { get; init; }
    public string?  EmployeeName   { get; init; }
    public int      Quantity       { get; init; }
    public decimal  UnitPrice      { get; init; }

    // 2026-12-02: bộ cột khớp MISA (thay Tỷ lệ CK/Thành tiền/Thuế suất/Tiền thuế/Tổng cộng).
    public bool     IsReturn       { get; init; }
    public decimal  SalesAmount    { get; init; }   // Doanh số bán
    public decimal  DiscountAmount { get; init; }   // Chiết khấu (dòng trả lại: âm)
    public int      ReturnQuantity { get; init; }   // Tổng số lượng trả lại
    public decimal  ReturnValue    { get; init; }   // Giá trị trả lại

    // 2026-12-31: cột tuỳ chọn (chuột phải tiêu đề cột để ẩn/hiện).
    public string   CustomerPhone     { get; init; } = "";
    public string   CustomerAddress   { get; init; } = "";
    public bool     IsPromotion       { get; init; }
    public int      PromotionQuantity { get; init; }   // Số lượng KM (hàng khuyến mại không thu tiền)

    // "Giá trị giảm giá" (giảm giá riêng, khác chiết khấu) chưa được model trong domain — luôn 0,
    // giống báo cáo tổng hợp (xem Sales/docs/sales.md BE).
    public decimal  PriceReductionValue => 0m;

    public static SalesOrderReportLineItem FromDto(SalesOrderReportLineDto dto) => new()
    {
        OrderId        = dto.OrderId,
        DocumentNumber = dto.DocumentNumber,
        AccountingDate = dto.AccountingDate.ToLocalTime(),
        DocumentDate   = dto.DocumentDate.ToLocalTime(),
        Description    = dto.Description,
        CustomerCode   = dto.CustomerCode,
        CustomerName   = dto.CustomerName,
        ProductCode    = dto.ProductCode,
        ProductName    = dto.ProductName,
        Unit           = dto.Unit,
        Category       = dto.Category,
        EmployeeName   = dto.EmployeeName,
        Quantity       = dto.Quantity,
        UnitPrice      = dto.UnitPrice,
        IsReturn       = dto.IsReturn,
        SalesAmount    = dto.SalesAmount,
        DiscountAmount = dto.DiscountAmount,
        ReturnQuantity = dto.ReturnQuantity,
        ReturnValue    = dto.ReturnValue,
        CustomerPhone     = dto.CustomerPhone ?? "",
        CustomerAddress   = dto.CustomerAddress ?? "",
        IsPromotion       = dto.IsPromotion,
        PromotionQuantity = dto.PromotionQuantity,
    };
}
