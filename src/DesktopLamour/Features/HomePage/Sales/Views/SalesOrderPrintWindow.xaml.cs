// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Globalization;
using System.Linq;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DesktopLamour.Features.HomePage.Sales.Data.Services.Dtos;

namespace DesktopLamour.Features.HomePage.Sales.Views;

public partial class SalesOrderPrintWindow : Window
{
    private SalesOrderResponseDto? _order;

    public SalesOrderPrintWindow()
    {
        InitializeComponent();
    }

    public void Initialize(SalesOrderResponseDto order, string? customerPhone, string? customerAddress)
    {
        _order = order;
        InvoiceViewer.Document = BuildInvoiceDocument(order, customerPhone, customerAddress);
    }

    private void PrintButton_Click(object sender, RoutedEventArgs e)
    {
        var document = InvoiceViewer.Document;
        if (document is null) return;

        var printDialog = new PrintDialog();
        printDialog.PrintTicket.PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA5);
        if (printDialog.ShowDialog() != true) return;

        // Force A5 regardless of what the selected printer reports as its printable area —
        // the invoice is laid out for A5, not whatever paper the printer defaulted to.
        document.PageHeight  = A5PageHeight;
        document.PageWidth   = A5PageWidth;
        document.PagePadding = new Thickness(14);
        document.ColumnWidth = A5PageWidth;

        IDocumentPaginatorSource paginatorSource = document;
        printDialog.PrintDocument(paginatorSource.DocumentPaginator, $"Hóa đơn bán hàng {_order?.DocumentNumber}");
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private const double MmToDip = 96.0 / 25.4;
    private static readonly double A5PageWidth  = 148 * MmToDip;
    private static readonly double A5PageHeight = 210 * MmToDip;

    // STT | TÊN SẢN PHẨM (2 cột vật lý) | SL | ĐƠN GIÁ | CK (%) | THÀNH TIỀN — tổng 490, vừa khít
    // bề ngang trang A5, muốn nới cột nào phải lấy từ cột khác.
    // 2026-12-13 (khớp mẫu MISA): chỉ còn 1 cột tiền THÀNH TIỀN (bỏ THUẾ SUẤT, TỔNG CỘNG) — thuế và
    // tổng thanh toán nằm ở 3 dòng cuối bảng, số tiền thẳng dưới cột THÀNH TIỀN.
    private static readonly int[] ProductTableColumnWidths = { 26, 174, 54, 26, 70, 40, 100 };

    // Số ô "logic" của 1 dòng hàng — ô TÊN SẢN PHẨM chiếm 2 cột vật lý, chỉ để dòng "Thuế suất /
    // Tiền thuế" chia được đôi ở khoảng giữa bảng.
    private const int ProductNameColumnSpan = 2;

    // Khối thông tin khách hàng (Tên/Điện thoại/Địa chỉ/PT giao hàng/PT thanh toán) — font & khoảng
    // cách dòng cho thoáng như hoá đơn MISA. Dòng Tên khách hàng dùng CustomerInfoFontSize + 1.
    private const double CustomerInfoFontSize = 15;
    private const double CustomerInfoLineGap  = 8;

    private static readonly SolidColorBrush OuterBorderBrush = new(Color.FromRgb(0x9D, 0xC1, 0xE0));

    // Số dòng text trong header (tên công ty + 4 dòng thông tin) và LineHeight tương ứng — dùng để
    // tính chiều cao vùng float của logo (xem BuildInvoiceDocument), phải khớp với số Run/LineBreak
    // thực tế thêm vào headerPara bên dưới nếu sau này đổi nội dung header.
    private const int HeaderTextLineCount = 4;
    private const double HeaderLineHeight = 15;

    private static FlowDocument BuildInvoiceDocument(
        SalesOrderResponseDto order, string? customerPhone, string? customerAddress)
    {
        var doc = new FlowDocument
        {
            FontFamily    = new FontFamily("Segoe UI"),
            FontSize      = 13,
            // FlowDocument mặc định TextAlignment = Justify — mọi Paragraph không set alignment
            // riêng (vd headerPara tên công ty, bị wrap cạnh logo) bị kéo giãn khoảng cách chữ để
            // full-justify, gây khoảng trắng lớn bất thường giữa các từ. Các Paragraph cần Center/
            // Right đều đã tự override bên dưới nên đặt Left ở đây là an toàn cho toàn bộ tài liệu.
            TextAlignment = TextAlignment.Left,
            Background    = Brushes.White,
            PagePadding   = new Thickness(16),
            PageWidth     = A5PageWidth,
            PageHeight    = A5PageHeight,
            ColumnWidth   = A5PageWidth,
        };

        // Outer frame — everything below is added to `content` (the bordered cell),
        // not directly to `doc.Blocks`, so the whole invoice sits inside one border.
        var frame = new Table { CellSpacing = 0 };
        frame.Columns.Add(new TableColumn());
        var frameRow = new TableRow();
        var content = new TableCell
        {
            BorderBrush     = OuterBorderBrush,
            BorderThickness = new Thickness(1.2),
            Padding         = new Thickness(14),
        };
        frameRow.Cells.Add(content);
        var frameGroup = new TableRowGroup();
        frameGroup.Rows.Add(frameRow);
        frame.RowGroups.Add(frameGroup);
        doc.Blocks.Add(frame);

        // ── Header: logo (floated left) + company info (wraps beside it) ────
        // NOTE: a nested Table with a Star column here previously caused the
        // company info to render as one-character-per-line at the page's far
        // right edge — nested Table + Star column sizing is unreliable in
        // FlowDocument. Floater is the purpose-built mechanism for "image on
        // one side, text wraps around it" and doesn't have that failure mode.
        var logoImage = new Image
        {
            Source  = new BitmapImage(new Uri("pack://application:,,,/Assets/Images/lamour-logo.png")),
            Width   = 120,
            Height  = 40,
            Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Top,
        };
        // Floater chỉ chiếm chỗ cao bằng nội dung bên trong nó (ảnh logo = 40px) — nhưng đoạn text
        // bên cạnh có 5 dòng × LineHeight 15 = 75px. Qua khỏi 40px của ảnh, FlowDocument coi như hết
        // vùng float nên dòng cuối ("Số tài khoản...") bị đẩy về căn lề trái toàn Paragraph thay vì
        // tiếp tục thụt vào ngang hàng các dòng phía trên → lệch trái. Bọc logo trong Border cao bằng
        // đúng tổng chiều cao text (HeaderTextLineCount × LineHeight) để vùng float phủ hết cả 5 dòng.
        var logoContainer = new Border { Child = logoImage, MinHeight = HeaderTextLineCount * HeaderLineHeight };
        var logoFloater = new Floater
        {
            Width               = 135,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin              = new Thickness(0, 0, 10, 6),
        };
        logoFloater.Blocks.Add(new BlockUIContainer(logoContainer));

        var headerPara = new Paragraph { Margin = new Thickness(0, 0, 0, 10), LineHeight = HeaderLineHeight };
        headerPara.Inlines.Add(logoFloater);
        // FontSize 15 gần khít bề rộng còn lại cạnh logo (Floater 135px) — chuỗi 38 ký tự này vỡ
        // dòng thành 2 hàng. Hạ xuống 13 để chắc chắn nằm gọn 1 hàng thay vì đoán lại theo px.
        headerPara.Inlines.Add(new Bold(new Run("CÔNG TY TNHH THƯƠNG MẠI DỊCH VỤ LAMOUR")) { FontSize = 13 });
        headerPara.Inlines.Add(new LineBreak());
        headerPara.Inlines.Add(new Run("Số 110/20/38 Đường số 30, Phường An Nhơn, TP Hồ Chí Minh.") { FontSize = 12 });
        headerPara.Inlines.Add(new LineBreak());
        headerPara.Inlines.Add(new Run("Mã số thuế: 0319088143") { FontSize = 12 });
        headerPara.Inlines.Add(new LineBreak());
        headerPara.Inlines.Add(new Run("Tel: 0868858975 - Website: www.skincoachlamour.com") { FontSize = 12 });
        // 2026-09-16: bỏ hẳn dòng "Số tài khoản..." theo yêu cầu (không hiển thị số tài khoản ngân
        // hàng trên hóa đơn) — HeaderTextLineCount bên dưới đã hạ 5→4 cho khớp số dòng thật còn lại.
        content.Blocks.Add(headerPara);

        // Title + invoice number từng nằm chung 1 hàng trong bảng 3 cột (đệm | tiêu đề | Số HĐ) —
        // cột "Số HĐ" bị ép cứng theo pixel (120 → 140) nên vẫn cắt ký tự cuối khi in thật (không
        // tăng được PageWidth vì giấy in vật lý cố định 148mm). Từng thử tách thành 2 Paragraph trần
        // (không bọc Table) để mỗi dòng chiếm trọn bề ngang — nhưng Paragraph (khác Table) BỊ
        // Floater logo phía trên "tràn" vào, ăn mất phần bên trái của dòng đầu, khiến tiêu đề canh
        // giữa bị lệch phải. Table thì luôn bỏ qua Floater và chiếm đúng Width khai báo, nên bọc lại
        // 2 dòng vào 1 Table 1-cột full-width (không chia 3 cột như bản gốc) — vừa tránh Floater vừa
        // không còn cột hẹp nào để mã chứng từ bị cắt.
        const double titleTableWidth = 495;
        var titleTable = new Table { Margin = new Thickness(0, 4, 0, 0) };
        titleTable.Columns.Add(new TableColumn { Width = new GridLength(titleTableWidth) });
        var titleGroup = new TableRowGroup();

        var titlePara = new Paragraph(new Bold(new Run("HÓA ĐƠN BÁN HÀNG")) { FontSize = 20 })
        {
            TextAlignment = TextAlignment.Center,
        };
        var titleRow = new TableRow();
        titleRow.Cells.Add(new TableCell(titlePara) { Padding = new Thickness(0, 0, 0, 2) });
        titleGroup.Rows.Add(titleRow);

        var invoiceNoPara = new Paragraph { TextAlignment = TextAlignment.Right, FontSize = 14 };
        invoiceNoPara.Inlines.Add(new Run("Số HĐ: "));
        invoiceNoPara.Inlines.Add(new Run(order.DocumentNumber) { Foreground = Brushes.Red, FontWeight = FontWeights.Bold });
        var invoiceNoRow = new TableRow();
        invoiceNoRow.Cells.Add(new TableCell(invoiceNoPara) { Padding = new Thickness(0, 0, 0, 10) });
        titleGroup.Rows.Add(invoiceNoRow);

        titleTable.RowGroups.Add(titleGroup);
        content.Blocks.Add(titleTable);

        // Customer info
        // 2026-12-02 (theo yêu cầu, khớp MISA): khối thông tin khách hàng từng chen sát nhau (font 13-14,
        // cách dòng 4) — tăng font lên CustomerInfoFontSize và cách dòng CustomerInfoLineGap cho thoáng
        // như hoá đơn MISA; nhãn "Tên khách hàng:" để thường, chỉ tên khách in đậm (giống MISA).
        var customerNamePara = new Paragraph { FontSize = CustomerInfoFontSize + 1, Margin = new Thickness(0, 0, 0, CustomerInfoLineGap) };
        customerNamePara.Inlines.Add(new Run("Tên khách hàng: "));
        customerNamePara.Inlines.Add(new Bold(new Run(order.CustomerName)));
        content.Blocks.Add(customerNamePara);
        // Ẩn hẳn dòng "Điện thoại" (không chỉ để trống sau dấu ":") khi tên khách hàng đã bị gõ
        // đè khác tên thật — customerPhone truyền vào null trong trường hợp đó (xem ShowPrintPreview).
        if (!string.IsNullOrWhiteSpace(customerPhone))
            content.Blocks.Add(new Paragraph(new Run($"Điện thoại: {customerPhone}")) { FontSize = CustomerInfoFontSize, Margin = new Thickness(0, 0, 0, CustomerInfoLineGap) });
        content.Blocks.Add(new Paragraph(new Run($"Địa chỉ: {customerAddress}")) { FontSize = CustomerInfoFontSize, Margin = new Thickness(0, 0, 0, CustomerInfoLineGap) });
        // "PT giao hàng"/"PT thanh toán": dùng bảng 2 cột cố định thay vì nối chuỗi với khoảng
        // trắng cứng — trước đây vị trí "PT thanh toán" bị xô lệch tuỳ độ dài DeliveryMethod.
        var deliveryPaymentTable = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 12) };
        deliveryPaymentTable.Columns.Add(new TableColumn { Width = new GridLength(245) });
        deliveryPaymentTable.Columns.Add(new TableColumn { Width = new GridLength(245) });
        var deliveryPaymentRow = new TableRow();
        deliveryPaymentRow.Cells.Add(new TableCell(new Paragraph(new Run($"PT giao hàng: {order.DeliveryMethod}")) { FontSize = CustomerInfoFontSize }));
        deliveryPaymentRow.Cells.Add(new TableCell(new Paragraph(new Run($"PT thanh toán: {order.PaymentMethod}")) { FontSize = CustomerInfoFontSize }));
        var deliveryPaymentGroup = new TableRowGroup();
        deliveryPaymentGroup.Rows.Add(deliveryPaymentRow);
        deliveryPaymentTable.RowGroups.Add(deliveryPaymentGroup);
        content.Blocks.Add(deliveryPaymentTable);

        // Line items table
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        foreach (var width in ProductTableColumnWidths)
            table.Columns.Add(new TableColumn { Width = new GridLength(width) });

        var rowGroup = new TableRowGroup();
        rowGroup.Rows.Add(HeaderRow("STT", "TÊN SẢN PHẨM", "SL", "ĐƠN GIÁ", "CK (%)", "THÀNH TIỀN"));

        // 2026-12-15 (khớp MISA): đơn CHỈ có hàng khuyến mại thì ghi chú in 1 lần ở dòng cuối; đơn vừa
        // khuyến mại vừa có tiền thì ghi chú đi kèm từng dòng khuyến mại để phân biệt.
        var isPromotionOnly = order.Lines.Count > 0 && order.Lines.All(l => l.IsPromotion);

        int stt = 1;
        foreach (var line in order.Lines)
        {
            // Hàng khuyến mại: không hiển thị Đơn giá/CK/Thành tiền (đều = 0).
            if (line.IsPromotion)
            {
                rowGroup.Rows.Add(DataRow(
                    FormatStt(stt++),
                    isPromotionOnly ? line.ProductName : $"{line.ProductName} {PromotionNote}",
                    line.Quantity.ToString(),
                    "", "", ""));
                continue;
            }

            // Dòng Trừ cọc (sản phẩm cọc, Thành tiền âm): in dạng "(300.000)" đỏ, các cột khác trống.
            if (line.IsDepositProduct && line.Amount < 0m)
            {
                rowGroup.Rows.Add(DepositDeductionRow(FormatStt(stt++), line.ProductName, line.Amount));
                continue;
            }

            // Đơn giá đã xoá (= 0) và Thành tiền = 0: để trống Đơn giá/CK/Thành tiền
            // thay vì in hàng loạt số 0 gây rối — giữ lại tên + SL. Dòng Đặt cọc (Thành tiền
            // nhập tay ≠ 0) không rơi vào nhánh này.
            if (line.UnitPrice == 0m && line.Amount == 0m)
            {
                rowGroup.Rows.Add(DataRow(
                    FormatStt(stt++),
                    line.ProductName,
                    line.Quantity.ToString(),
                    "", "", ""));
                continue;
            }

            // Dòng "Đặt cọc" (sản phẩm IsDepositProduct): Đơn giá/CK vô nghĩa (số tiền
            // cọc nhập tay qua Thành tiền thủ công, không phải Quantity × UnitPrice) — để trống
            // giống cách dòng khuyến mại ẩn các cột không áp dụng.
            rowGroup.Rows.Add(DataRow(
                FormatStt(stt++),
                line.ProductName,
                line.Quantity.ToString(),
                line.IsDepositProduct ? "" : FormatMoney(line.UnitPrice),
                // "35%", "40%" — không in ",00"; giữ phần lẻ nếu có (vd "37,5%"). CK 0% thì để trống.
                line.IsDepositProduct || line.DiscountRate == 0m ? "" : $"{line.DiscountRate.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN"))}%",
                FormatMoney(line.Amount)));
        }

        if (isPromotionOnly)
            rowGroup.Rows.Add(DataRow("", PromotionNote, "", "", "", ""));

        // 3 dòng tổng + Ghi chú đơn hàng — thêm làm các hàng cuối của CÙNG bảng sản phẩm (ColumnSpan)
        // thay vì Table riêng, để mép các hàng liền nhau, không có khoảng cách/border đôi.
        //
        // Dòng Trừ cọc là 1 SalesOrderLine bình thường (Thành tiền âm) nên order.TotalAmount +
        // order.TotalTaxAmount đã bao gồm khoản trừ — không cần trừ thêm gì ở đây.
        var netGrandTotal = order.TotalAmount + order.TotalTaxAmount;

        // Đơn có nhiều mức thuế thì liệt kê hết ("8%, 10%"); không dòng nào chịu thuế thì để trống.
        var taxRates = string.Join(", ", order.Lines
            .Where(l => !l.IsPromotion && !l.IsDepositProduct && l.TaxRate != 0m && l.Amount != 0m)
            .Select(l => l.TaxRate)
            .Distinct()
            .OrderBy(r => r)
            .Select(r => $"{r.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN"))}%"));

        // 2026-12-13 (theo mẫu hoá đơn GTGT người dùng gửi): Cộng tiền hàng / Thuế suất + Tiền thuế /
        // Tổng cộng tiền thanh toán.
        rowGroup.Rows.Add(TotalRow("Cộng tiền hàng", order.TotalAmount));
        rowGroup.Rows.Add(TaxRow(taxRates, order.TotalTaxAmount));
        rowGroup.Rows.Add(TotalRow("Tổng cộng tiền thanh toán", netGrandTotal));

        // Ghi chú đơn hàng — always rendered as a bordered row, empty or not.
        // 2026-12-14: in đậm lại nhãn "GHI CHÚ ĐƠN HÀNG" theo yêu cầu.
        var notePara = new Paragraph { Margin = new Thickness(0) };
        notePara.Inlines.Add(new Bold(new Run("GHI CHÚ ĐƠN HÀNG: ")));
        notePara.Inlines.Add(new Run(order.Notes ?? string.Empty));
        var noteRow = new TableRow();
        noteRow.Cells.Add(new TableCell(notePara)
        {
            ColumnSpan      = ProductTableColumnWidths.Length,
            BorderBrush     = Brushes.Black,
            BorderThickness = new Thickness(0.5),
            Padding         = new Thickness(6, 5, 6, 5),
        });
        rowGroup.Rows.Add(noteRow);

        table.RowGroups.Add(rowGroup);
        content.Blocks.Add(table);

        content.Blocks.Add(new Paragraph(new Run($"Ngày {order.DocumentDate.Day:D2} Tháng {order.DocumentDate.Month:D2} Năm {order.DocumentDate.Year}"))
        {
            TextAlignment = TextAlignment.Right,
            FontSize      = 14,
            Margin        = new Thickness(0, 10, 0, 0),
        });

        var signTable = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        for (int i = 0; i < 4; i++) signTable.Columns.Add(new TableColumn());
        var signRow = new TableRow();
        foreach (var label in new[] { "Thủ kho", "Người nhận hàng", "Nhân viên giao hàng", "Người viết hóa đơn" })
        {
            signRow.Cells.Add(new TableCell(new Paragraph(new Bold(new Run(label))) { TextAlignment = TextAlignment.Center, FontSize = 14, Margin = new Thickness(0) })
            {
                // Extra bottom padding leaves blank space below the label for an actual signature.
                Padding = new Thickness(3, 3, 3, 48),
            });
        }
        var signGroup = new TableRowGroup();
        signGroup.Rows.Add(signRow);
        signTable.RowGroups.Add(signGroup);
        content.Blocks.Add(signTable);

        // FlowDocumentScrollViewer (dùng cho preview trong app) chỉ dùng PageWidth để giới hạn bề
        // ngang — chiều cao tự co theo đúng nội dung, KHÔNG tự kéo nền trắng ra đủ PageHeight như
        // khi in thật (in dùng DocumentPaginator, có tôn trọng PageHeight). Hóa đơn ít dòng sản
        // phẩm vì vậy nhìn giống hình chữ nhật nằm ngang thay vì tờ giấy đứng. Chèn 1 spacer vô
        // hình ở cuối, cao bằng phần còn thiếu để bù đủ 1 trang — chỉ là ước lượng gần đúng
        // (Block/TableCell không expose được chiều cao đã render thật), không ảnh hưởng gì tới
        // hóa đơn đã dài hơn 1 trang (kẹp về 0, không âm).
        var estimatedContentHeight = EstimateContentHeight(order.Lines.Count + (isPromotionOnly ? 1 : 0));
        var spacerHeight = Math.Max(0, A5PageHeight - estimatedContentHeight);
        content.Blocks.Add(new BlockUIContainer(new Border { MinHeight = spacerHeight }));

        return doc;
    }

    private const double TotalLabelFontSize = 12;
    private const double TotalValueFontSize = 14;

    private static Paragraph TotalLabel(string label, TextAlignment alignment)
    {
        var para = new Paragraph { TextAlignment = alignment, FontSize = TotalLabelFontSize, Margin = new Thickness(0) };
        para.Inlines.Add(new Bold(new Run($"{label}:")));
        return para;
    }

    private static TableCell BorderedCell(Paragraph para, int columnSpan, Thickness border) => new(para)
    {
        ColumnSpan      = columnSpan,
        BorderBrush     = Brushes.Black,
        BorderThickness = border,
        Padding         = new Thickness(3, 6, 3, 6),
    };

    private static TableCell TotalValueCell(decimal value) => BorderedCell(
        new Paragraph(new Bold(new Run(FormatMoney(value))))
        {
            TextAlignment = TextAlignment.Right,
            FontSize      = TotalValueFontSize,
            Margin        = new Thickness(0),
        },
        1, new Thickness(0.5));

    private static TableRow TotalRow(string label, decimal value)
    {
        var row = new TableRow();
        row.Cells.Add(BorderedCell(TotalLabel(label, TextAlignment.Right),
            ProductTableColumnWidths.Length - 1, new Thickness(0.5)));
        row.Cells.Add(TotalValueCell(value));
        return row;
    }

    // Dòng giữa: "Thuế suất GTGT" bên trái, "Tiền thuế GTGT" bên phải, không kẻ vạch ngăn giữa 2 nhãn.
    private static TableRow TaxRow(string taxRates, decimal taxAmount)
    {
        const int rateColumnSpan = 2;
        var ratePara = TotalLabel("Thuế suất GTGT", TextAlignment.Left);
        // Đường chấm dưới số thuế suất như mẫu MISA; NBSP hai bên để đường chấm dài hơn con số.
        ratePara.Inlines.Add(new Run(" "));
        ratePara.Inlines.Add(new Run($"\u00a0\u00a0\u00a0{taxRates}\u00a0\u00a0\u00a0")
        {
            TextDecorations = new TextDecorationCollection
            {
                new TextDecoration
                {
                    Location = TextDecorationLocation.Underline,
                    Pen      = new Pen(Brushes.Black, 1) { DashStyle = DashStyles.Dot },
                },
            },
        });

        var row = new TableRow();
        row.Cells.Add(BorderedCell(ratePara, rateColumnSpan, new Thickness(0.5, 0.5, 0, 0.5)));
        row.Cells.Add(BorderedCell(TotalLabel("Tiền thuế GTGT", TextAlignment.Right),
            ProductTableColumnWidths.Length - 1 - rateColumnSpan, new Thickness(0, 0.5, 0.5, 0.5)));
        row.Cells.Add(TotalValueCell(taxAmount));
        return row;
    }

    private const int AmountColumnIndex = 5;

    private const string PromotionNote = "(Hàng khuyến mại không thu tiền)";

    private static string FormatStt(int stt) => stt.ToString("00");

    // Cột "TÊN SẢN PHẨM" luôn ở index 1 trong mọi hàng của bảng sản phẩm — tên hàng căn trái
    // (riêng nhãn cột ở header căn giữa), các cột còn lại (số lượng/tiền/%) căn giữa.
    private const int ProductNameColumnIndex = 1;

    // Header dùng font nhỏ hơn data (11 thay vì 13 kế thừa từ FlowDocument) — nhãn cột in đậm
    // ("THÀNH TIỀN") dài hơn giá trị bên dưới nên dễ vỡ dòng hơn dữ liệu dù
    // cùng font size; hạ riêng font header (không đụng font data) để chắc chắn nằm gọn 1 hàng.
    private const double HeaderFontSize = 10;

    private static TableRow HeaderRow(params string[] headers)
    {
        var row = new TableRow { Background = Brushes.WhiteSmoke };
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = new TableCell(new Paragraph(new Bold(new Run(headers[i]))) { TextAlignment = TextAlignment.Center, FontSize = HeaderFontSize })
            {
                // Padding ngang giảm còn 2 (trước 4) để bù chỗ cho font size lớn hơn (11 → 12) trong
                // các cột hẹp cố định (CK/ĐƠN GIÁ/THÀNH TIỀN/TỔNG CỘNG) mà không phải nới thêm bề rộng
                // cột — bảng đã gần kín bề ngang trang A5, không còn nhiều chỗ trống để nới.
                Padding         = new Thickness(1, 6, 1, 6),
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
            };
            if (i == ProductNameColumnIndex) cell.ColumnSpan = ProductNameColumnSpan;
            row.Cells.Add(cell);
        }
        return row;
    }

    // CK (%) nằm trong cột hẹp nên dùng font nhỏ hơn data thường để "37,5%" không xuống dòng.
    private const int DiscountRateColumnIndex = 4;
    private const double NarrowColumnFontSize = 11;

    private static TableRow DataRow(params string[] values)
    {
        var row = new TableRow();
        for (var i = 0; i < values.Length; i++)
        {
            var isMoneyColumn = i == AmountColumnIndex;
            var alignment = i == ProductNameColumnIndex ? TextAlignment.Left
                : isMoneyColumn ? TextAlignment.Right : TextAlignment.Center;
            var isNarrowColumn = i == DiscountRateColumnIndex;
            var para = new Paragraph(new Run(values[i])) { TextAlignment = alignment };
            if (isNarrowColumn) para.FontSize = NarrowColumnFontSize;
            var cell = new TableCell(para)
            {
                Padding         = new Thickness(1, 6, isMoneyColumn ? 3 : 1, 6),
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
            };
            if (i == ProductNameColumnIndex) cell.ColumnSpan = ProductNameColumnSpan;
            row.Cells.Add(cell);
        }
        return row;
    }

    private static TableRow DepositDeductionRow(string stt, string productName, decimal amount)
    {
        var negativeText = $"({Math.Abs(amount).ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))})";
        var row = new TableRow();
        var values = new[] { stt, productName, "", "", "", negativeText };
        for (var i = 0; i < values.Length; i++)
        {
            var isMoneyColumn = i == AmountColumnIndex; // Thành tiền / Tổng cộng
            var alignment = i == ProductNameColumnIndex ? TextAlignment.Left
                : isMoneyColumn ? TextAlignment.Right : TextAlignment.Center;
            var run = new Run(values[i]) { Foreground = isMoneyColumn ? Brushes.Red : Brushes.Black };
            var cell = new TableCell(new Paragraph(run) { TextAlignment = alignment })
            {
                Padding         = new Thickness(4, 6, isMoneyColumn ? 3 : 4, 6),
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
            };
            if (i == ProductNameColumnIndex) cell.ColumnSpan = ProductNameColumnSpan;
            row.Cells.Add(cell);
        }
        return row;
    }

    private static string FormatMoney(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

    // Ước lượng thô chiều cao (DIU) của toàn bộ nội dung hóa đơn theo số dòng sản phẩm — dùng để
    // tính spacer bù đủ 1 trang cho preview (xem chỗ gọi). Không cần chính xác tuyệt đối, chỉ cần
    // đủ gần để hóa đơn ngắn không còn nhìn như hình chữ nhật nằm ngang.
    private static double EstimateContentHeight(int lineCount)
    {
        // 2026-09-16: 112 → 97 (bớt 1 × HeaderLineHeight) — đã bỏ dòng "Số tài khoản...", header giờ
        // còn 4 dòng thông tin công ty thay vì 5 (xem HeaderTextLineCount).
        const double header          = 97; // logo + 4 dòng thông tin công ty
        const double title           = 42;  // "HÓA ĐƠN BÁN HÀNG" + Số HĐ
        const double customerInfo    = 128; // Tên KH/Điện thoại/Địa chỉ + PT giao hàng-thanh toán (font 15-16, cách dòng 8)
        const double tableHeaderRow  = 36;
        const double perProductRow   = 40;  // xấp xỉ, dài hơn nếu tên sản phẩm wrap 2 dòng
        const double totalsRow       = 96;  // 3 dòng tổng
        const double notesRow        = 38;
        const double dateAndSignature = 90;  // dòng Ngày... + khoảng trống chữ ký có chủ đích
        const double framePadding    = 28;  // Padding(14) x2 của outer frame
        const double pagePadding     = 32;  // PagePadding(16) x2

        return header + title + customerInfo + tableHeaderRow + (perProductRow * lineCount)
            + totalsRow + notesRow + dateAndSignature + framePadding + pagePadding;
    }
}
