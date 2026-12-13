// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Text.Json.Serialization;

namespace DesktopLamour.Features.HomePage.Warehouse.Data.Services.Dtos;

public class OpeningStockImportResultDto
{
    [JsonPropertyName("applied")]         public bool Applied { get; set; }
    [JsonPropertyName("rows")]            public List<OpeningStockRowDto> Rows { get; set; } = new();
    [JsonPropertyName("errors")]          public List<string> Errors { get; set; } = new();
    [JsonPropertyName("warnings")]        public List<string> Warnings { get; set; } = new();
    [JsonPropertyName("receipt_numbers")] public List<string> ReceiptNumbers { get; set; } = new();
}

public class OpeningStockRowDto
{
    [JsonPropertyName("warehouse_name")] public string WarehouseName { get; set; } = "";
    [JsonPropertyName("product_code")]   public string ProductCode { get; set; } = "";
    [JsonPropertyName("product_name")]   public string ProductName { get; set; } = "";
    [JsonPropertyName("current_qty")]    public int CurrentQty { get; set; }
    [JsonPropertyName("file_qty")]       public int FileQty { get; set; }
    [JsonPropertyName("delta_qty")]      public int DeltaQty { get; set; }
}
