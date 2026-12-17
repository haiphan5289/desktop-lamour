// Copyright © 2026 DesktopLamour. All rights reserved.
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopLamour.Features.HomePage.Warehouse.Data.Services;
using DesktopLamour.Features.HomePage.Warehouse.Data.Services.Dtos;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace DesktopLamour.Features.HomePage.Warehouse.ViewModels;

// Nhập tồn kho đầu kỳ: chọn file "Tổng hợp tồn kho" của MISA → xem trước → nhập.
public partial class ImportOpeningStockViewModel : ObservableObject
{
    private readonly IWarehouseReceiptService _service;
    private readonly ILogger<ImportOpeningStockViewModel> _logger;

    [ObservableProperty] private string   _filePath   = string.Empty;
    [ObservableProperty] private DateTime _cutoffDate = DateTime.Today.AddDays(-1);
    [ObservableProperty] private bool     _isBusy;
    [ObservableProperty] private string   _summary    = "Chọn file Excel \"Tổng hợp tồn kho\" xuất từ MISA, rồi bấm Xem trước.";
    [ObservableProperty] private string   _messages   = string.Empty;
    [ObservableProperty] private IReadOnlyList<OpeningStockRowDto> _rows = [];
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportCommand))]
    private bool _canImport;

    // Đã ghi phiếu nhập — màn gọi cần nạp lại báo cáo.
    public bool HasImported { get; private set; }

    public ImportOpeningStockViewModel(IWarehouseReceiptService service, ILogger<ImportOpeningStockViewModel> logger)
    {
        _service = service;
        _logger  = logger;
    }

    // Đổi file/ngày thì bản xem trước cũ hết giá trị — bắt xem lại trước khi nhập.
    partial void OnFilePathChanged(string value)     => ResetPreview();
    partial void OnCutoffDateChanged(DateTime value) => ResetPreview();

    private void ResetPreview()
    {
        CanImport = false;
        Rows      = [];
        Messages  = string.Empty;
        Summary   = "Bấm Xem trước để kiểm tra trước khi nhập.";
    }

    [RelayCommand]
    private void ChooseFile()
    {
        var dialog = new OpenFileDialog
        {
            Title  = "Chọn file Tổng hợp tồn kho",
            Filter = "Excel files (*.xlsx)|*.xlsx",
        };
        if (dialog.ShowDialog() == true) FilePath = dialog.FileName;
    }

    [RelayCommand]
    private Task PreviewAsync(CancellationToken ct = default) => RunAsync(apply: false, ct);

    [RelayCommand(CanExecute = nameof(CanImport))]
    private async Task ImportAsync(CancellationToken ct = default)
    {
        var confirm = System.Windows.MessageBox.Show(
            $"Đưa tồn về đúng số trong file ngày {CutoffDate:dd/MM/yyyy}:\n" +
            $"- Nhập thêm {Rows.Count(r => r.DeltaQty > 0)} dòng\n" +
            $"- Giảm bớt {Rows.Count(r => r.DeltaQty < 0)} dòng\n" +
            "Phần mềm sẽ tạo phiếu nhập kho (và phiếu điều chỉnh giảm) rồi ghi sổ luôn.",
            "Xác nhận nhập tồn kho",
            System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question);
        if (confirm != System.Windows.MessageBoxResult.Yes) return;

        await RunAsync(apply: true, ct);
    }

    private async Task RunAsync(bool apply, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(FilePath))
        {
            Summary = "Chưa chọn file.";
            return;
        }

        IsBusy = true;
        try
        {
            await using var stream = File.OpenRead(FilePath);
            var result = await _service.ImportOpeningStockAsync(stream, Path.GetFileName(FilePath), CutoffDate, apply, ct);

            Rows     = result.Rows;
            Messages = string.Join(Environment.NewLine,
                result.Errors.Select(e => "❌ " + e).Concat(result.Warnings.Select(w => "⚠️ " + w)));

            var toImport = result.Rows.Count(r => r.DeltaQty != 0);
            if (result.Applied)
            {
                HasImported = true;
                CanImport   = false;
                Summary     = result.ReceiptNumbers.Count > 0
                    ? $"Đã nhập xong. Phiếu nhập: {string.Join(", ", result.ReceiptNumbers)}."
                    : "Tồn kho đã khớp file, không cần điều chỉnh.";
            }
            else
            {
                CanImport = result.Errors.Count == 0 && toImport > 0;
                Summary   = result.Errors.Count > 0
                    ? $"Có {result.Errors.Count} lỗi, sửa xong mới nhập được."
                    : $"{result.Rows.Count} dòng, cần điều chỉnh {toImport} dòng.";
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import opening stock from {File}", FilePath);
            CanImport = false;
            Summary   = "Không thực hiện được.";
            // Lỗi giữa chừng khi đang ghi có thể đã tạo một phần phiếu — báo cáo phải nạp lại.
            if (apply) HasImported = true;
            Messages  = "❌ " + ex.Message;
        }
        finally { IsBusy = false; }
    }
}
