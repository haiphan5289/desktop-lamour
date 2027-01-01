// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Text.Json.Serialization;

namespace DesktopLamour.Features.HomePage.Sales.Data.Services.Dtos;

public class SalesOrderReportLineDto
{
    [JsonPropertyName("order_id")]          public int      OrderId          { get; set; }
    [JsonPropertyName("document_number")]   public string   DocumentNumber   { get; set; } = "";
    [JsonPropertyName("accounting_date")]   public DateTime AccountingDate   { get; set; }
    [JsonPropertyName("document_date")]     public DateTime DocumentDate     { get; set; }
    [JsonPropertyName("description")]       public string?  Description      { get; set; }
    [JsonPropertyName("customer_id")]       public int      CustomerId       { get; set; }
    [JsonPropertyName("customer_code")]     public string   CustomerCode     { get; set; } = "";
    [JsonPropertyName("customer_name")]     public string   CustomerName     { get; set; } = "";
    [JsonPropertyName("employee_id")]       public int?     EmployeeId       { get; set; }
    [JsonPropertyName("employee_name")]     public string?  EmployeeName     { get; set; }
    [JsonPropertyName("product_id")]        public int      ProductId        { get; set; }
    [JsonPropertyName("product_code")]      public string   ProductCode      { get; set; } = "";
    [JsonPropertyName("product_name")]      public string   ProductName      { get; set; } = "";
    [JsonPropertyName("unit")]              public string   Unit             { get; set; } = "";
    [JsonPropertyName("category")]          public string?  Category         { get; set; }
    [JsonPropertyName("quantity")]          public int      Quantity         { get; set; }
    [JsonPropertyName("unit_price")]        public decimal  UnitPrice        { get; set; }
    [JsonPropertyName("discount_rate")]     public decimal  DiscountRate     { get; set; }
    [JsonPropertyName("amount")]            public decimal  Amount           { get; set; }
    [JsonPropertyName("tax_rate")]          public decimal  TaxRate          { get; set; }
    [JsonPropertyName("tax_amount")]        public decimal  TaxAmount        { get; set; }

    // 2026-12-02: bộ cột "Sổ chi tiết bán hàng" khớp MISA — công thức tính nằm ở BE
    // (GetSalesOrderReportUseCase). Dòng IsReturn = chứng từ hàng bán bị trả lại (OrderId là Id chứng
    // từ TRẢ LẠI, không mở được popup Chứng từ bán hàng).
    [JsonPropertyName("is_return")]         public bool     IsReturn         { get; set; }
    [JsonPropertyName("sales_amount")]      public decimal  SalesAmount      { get; set; }
    [JsonPropertyName("discount_amount")]   public decimal  DiscountAmount   { get; set; }
    [JsonPropertyName("return_quantity")]   public int      ReturnQuantity   { get; set; }
    [JsonPropertyName("return_value")]      public decimal  ReturnValue      { get; set; }

    // 2026-12-31: cột tuỳ chọn SĐT/Địa chỉ khách + Số lượng KM (dòng khuyến mại: Quantity = 0).
    [JsonPropertyName("customer_phone")]     public string   CustomerPhone     { get; set; } = "";
    [JsonPropertyName("customer_address")]   public string   CustomerAddress   { get; set; } = "";
    [JsonPropertyName("is_promotion")]       public bool     IsPromotion       { get; set; }
    [JsonPropertyName("promotion_quantity")] public int      PromotionQuantity { get; set; }
}
