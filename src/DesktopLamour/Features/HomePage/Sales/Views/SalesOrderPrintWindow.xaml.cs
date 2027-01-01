// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Globalization;
using System.Linq;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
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

    private string? _customerPhone;
    private string? _customerAddress;

    public void Initialize(SalesOrderResponseDto order, string? customerPhone, string? customerAddress)
    {
        _order           = order;
        _customerPhone   = customerPhone;
        _customerAddress = customerAddress;
        ShowPreviewPages();
    }

    // Preview = đúng các trang sẽ in (mỗi trang 1 tờ A5), xếp dọc.
    private void ShowPreviewPages()
    {
        var paginator = CreatePaginator();
        PreviewPages.Children.Clear();
        for (var i = 0; i < paginator.PageCount; i++)
        {
            var pageView = new DocumentPageView
            {
                DocumentPaginator = paginator,
                PageNumber        = i,
                Width             = A5PageWidth,
                Height            = A5PageHeight,
            };
            // Đường kẻ bảng vẽ theo từng điểm ảnh (không khử răng cưa) → mọi đường đều 1 điểm ảnh
            // rõ nét, không có đường mờ/mất tuỳ vị trí rơi vào nửa điểm ảnh. Chữ không bị ảnh hưởng.
            RenderOptions.SetEdgeMode(pageView, EdgeMode.Aliased);
            PreviewPages.Children.Add(new Border
            {
                Background = Brushes.White,
                Margin     = new Thickness(0, 0, 0, 16),
                Effect     = new DropShadowEffect { Color = Colors.Black, Direction = 270, ShadowDepth = 2, BlurRadius = 10, Opacity = 0.25 },
                Child      = pageView,
            });
        }
    }

    // Mỗi lần gọi dựng document mới: visual của 1 trang chỉ gắn được vào 1 chỗ (preview HOẶC máy in).
    private NumberedPaginator CreatePaginator()
    {
        var doc = BuildInvoiceDocument(_order!, _customerPhone, _customerAddress);
        return new NumberedPaginator(Paginate(doc));
    }

    private void PrintButton_Click(object sender, RoutedEventArgs e)
    {
        if (_order is null) return;

        var printDialog = new PrintDialog();
        // Force A5 regardless of what the selected printer reports as its printable area —
        // the invoice is laid out for A5, not whatever paper the printer defaulted to.
        printDialog.PrintTicket.PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA5);
        if (printDialog.ShowDialog() != true) return;

        printDialog.PrintDocument(CreatePaginator(), $"Hóa đơn bán hàng {_order.DocumentNumber}");
    }

    private static DocumentPaginator Paginate(FlowDocument doc)
    {
        var paginator = (DynamicDocumentPaginator)((IDocumentPaginatorSource)doc).DocumentPaginator;
        paginator.PageSize = new Size(A5PageWidth, A5PageHeight);
        paginator.ComputePageCount();
        return paginator;
    }

    // Ghi số trang "1/2" góc dưới phải (khớp MISA) — chỉ khi hoá đơn từ 2 tờ trở lên.
    private sealed class NumberedPaginator : DocumentPaginator
    {
        private readonly DocumentPaginator _inner;
        public NumberedPaginator(DocumentPaginator inner) => _inner = inner;

        public override bool IsPageCountValid => _inner.IsPageCountValid;
        public override int PageCount => _inner.PageCount;
        public override Size PageSize { get => _inner.PageSize; set => _inner.PageSize = value; }
        public override IDocumentPaginatorSource Source => _inner.Source;

        public override DocumentPage GetPage(int pageNumber)
        {
            var page = _inner.GetPage(pageNumber);
            if (PageCount < 2) return page;

            var number = new DrawingVisual();
            using (var dc = number.RenderOpen())
            {
                var text = new FormattedText($"{pageNumber + 1}/{PageCount}", CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI"), 11, Brushes.Black, 1.0);
                dc.DrawText(text, new Point(page.Size.Width - PageMargin - text.Width, page.Size.Height - PageMargin + 6));
            }

            var container = new ContainerVisual();
            container.Children.Add(page.Visual);
            container.Children.Add(number);
            return new DocumentPage(container, page.Size, page.BleedBox, page.ContentBox);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private const double MmToDip = 96.0 / 25.4;
    private static readonly double A5PageWidth  = 148 * MmToDip;
    private static readonly double A5PageHeight = 210 * MmToDip;

    // STT | TÊN SẢN PHẨM (2 cột vật lý) | SL | ĐƠN GIÁ | CK (%) | THÀNH TIỀN — tổng 503 = bề ngang
    // trang A5 trừ 2 lề (559.4 - 2×28 = 503.4), muốn nới cột nào phải lấy từ cột khác.
    // 2026-12-31: tổng cũ 490 làm lề phải rộng hơn lề trái ~13 — nới phần thiếu vào TÊN SẢN PHẨM (174 → 187).
    // 2026-12-13 (khớp mẫu MISA): chỉ còn 1 cột tiền THÀNH TIỀN (bỏ THUẾ SUẤT, TỔNG CỘNG) — thuế và
    // tổng thanh toán nằm ở 3 dòng cuối bảng, số tiền thẳng dưới cột THÀNH TIỀN.
    private static readonly int[] ProductTableColumnWidths = { 26, 187, 54, 26, 70, 40, 100 };

    // Số ô "logic" của 1 dòng hàng — ô TÊN SẢN PHẨM chiếm 2 cột vật lý, chỉ để dòng "Thuế suất /
    // Tiền thuế" chia được đôi ở khoảng giữa bảng.
    private const int ProductNameColumnSpan = 2;

    // Khối thông tin khách hàng (Tên/Điện thoại/Địa chỉ/PT giao hàng/PT thanh toán) — font & khoảng
    // cách dòng cho thoáng như hoá đơn MISA. Dòng Tên khách hàng dùng CustomerInfoFontSize + 1.
    private const double CustomerInfoFontSize = 15;
    // 2026-12-30: 8 → 4 để hoá đơn ngắn nằm gọn 1 tờ A5.
    private const double CustomerInfoLineGap  = 4;

    // Số dòng text trong header (tên công ty + 4 dòng thông tin) và LineHeight tương ứng — dùng để
    // tính chiều cao vùng float của logo (xem BuildInvoiceDocument), phải khớp với số Run/LineBreak
    // thực tế thêm vào headerPara bên dưới nếu sau này đổi nội dung header.
    private const int HeaderTextLineCount = 4;
    private const double HeaderLineHeight = 15;

    private const double PageMargin = 28;

    private const double InvoiceBaseFontSize = 13;

    private static FlowDocument CreateDocument() => new()
    {
        FontFamily    = new FontFamily("Segoe UI"),
        FontSize      = InvoiceBaseFontSize,
        // FlowDocument mặc định TextAlignment = Justify — mọi Paragraph không set alignment
        // riêng (vd headerPara tên công ty, bị wrap cạnh logo) bị kéo giãn khoảng cách chữ để
        // full-justify, gây khoảng trắng lớn bất thường giữa các từ. Các Paragraph cần Center/
        // Right đều đã tự override bên dưới nên đặt Left ở đây là an toàn cho toàn bộ tài liệu.
        TextAlignment = TextAlignment.Left,
        Background    = Brushes.White,
        PagePadding   = new Thickness(PageMargin),
        PageWidth     = A5PageWidth,
        PageHeight    = A5PageHeight,
        ColumnWidth   = A5PageWidth,
    };

    // 2026-12-21 (khớp MISA): hoá đơn dài cắt thành nhiều tờ A5. Mỗi tờ lặp lại đầu trang công ty +
    // hàng tiêu đề bảng; tiêu đề/khách hàng chỉ ở tờ 1; tổng tiền/ghi chú/chữ ký chỉ ở tờ cuối.
    // Số dòng mỗi tờ được đo bằng chính paginator của WPF (tên hàng dài/ghi chú dài đều tính đúng).
    // Block phải nằm thẳng trong document (không bọc khung Table ngoài) thì BreakPageBefore mới ăn.
    private static FlowDocument BuildInvoiceDocument(
        SalesOrderResponseDto order, string? customerPhone, string? customerAddress)
    {
        // 2026-12-30: dòng tổng + ghi chú nối tiếp sau dòng hàng trong CÙNG danh sách để chia trang theo
        // từng dòng — tờ trước được xếp kín (không còn đẩy cả khối tổng sang tờ sau rồi để trống nửa tờ).
        // Tờ cuối luôn giữ ít nhất 1 dòng của bảng đi kèm ngày + chữ ký.
        var productRows = ProductRows(order);
        var rows = productRows.Concat(TailRows(order)).ToList();

        List<Block> Page(int start, int count, bool isLast) => BuildPageBlocks(
            order, customerPhone, customerAddress, rows.GetRange(start, count),
            includeHeaderRow: start < productRows.Count, isFirst: start == 0, isLast: isLast);

        bool Fits(int start, int count, bool isLast)
        {
            var probe = CreateDocument();
            probe.Blocks.AddRange(Page(start, count, isLast));
            return Paginate(probe).PageCount <= 1;
        }

        var doc = CreateDocument();
        var from = 0;
        while (true)
        {
            var remaining = rows.Count - from;
            var take = remaining;
            var isLast = Fits(from, remaining, true);
            if (!isLast)
            {
                // Không vừa cả phần cuối: lấy nhiều dòng nhất có thể, chừa ≥ 1 dòng sang tờ sau.
                take = remaining - 1;
                while (take > 1 && !Fits(from, take, false)) take--;
                if (take < 1) { take = remaining; isLast = true; } // 1 dòng mà vẫn tràn → để WPF tự ngắt
            }

            var blocks = Page(from, take, isLast);
            if (from > 0) blocks[0].BreakPageBefore = true;
            doc.Blocks.AddRange(blocks);
            if (isLast) return doc;
            from += take;
        }
    }

    private static List<Block> BuildPageBlocks(
        SalesOrderResponseDto order, string? customerPhone, string? customerAddress,
        List<Func<TableRow>> rows, bool includeHeaderRow, bool isFirst, bool isLast)
    {
        var content = new List<Block>();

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
        content.Add(headerPara);
        if (isFirst)
        {

            // Title + invoice number từng nằm chung 1 hàng trong bảng 3 cột (đệm | tiêu đề | Số HĐ) —
            // cột "Số HĐ" bị ép cứng theo pixel (120 → 140) nên vẫn cắt ký tự cuối khi in thật (không
            // tăng được PageWidth vì giấy in vật lý cố định 148mm). Từng thử tách thành 2 Paragraph trần
            // (không bọc Table) để mỗi dòng chiếm trọn bề ngang — nhưng Paragraph (khác Table) BỊ
            // Floater logo phía trên "tràn" vào, ăn mất phần bên trái của dòng đầu, khiến tiêu đề canh
            // giữa bị lệch phải. Table thì luôn bỏ qua Floater và chiếm đúng Width khai báo, nên bọc lại
            // 2 dòng vào 1 Table 1-cột full-width (không chia 3 cột như bản gốc) — vừa tránh Floater vừa
            // không còn cột hẹp nào để mã chứng từ bị cắt.
            const double titleTableWidth = 503;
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
            invoiceNoRow.Cells.Add(new TableCell(invoiceNoPara) { Padding = new Thickness(0, 0, 0, 6) });
            titleGroup.Rows.Add(invoiceNoRow);

            titleTable.RowGroups.Add(titleGroup);
            content.Add(titleTable);

            // Customer info
            // 2026-12-02 (theo yêu cầu, khớp MISA): khối thông tin khách hàng từng chen sát nhau (font 13-14,
            // cách dòng 4) — tăng font lên CustomerInfoFontSize và cách dòng CustomerInfoLineGap cho thoáng
            // như hoá đơn MISA; nhãn "Tên khách hàng:" để thường, chỉ tên khách in đậm (giống MISA).
            var customerNamePara = new Paragraph { FontSize = CustomerInfoFontSize + 1, Margin = new Thickness(0, 0, 0, CustomerInfoLineGap) };
            customerNamePara.Inlines.Add(new Run("Tên khách hàng: "));
            customerNamePara.Inlines.Add(new Bold(new Run(order.CustomerName)));
            content.Add(customerNamePara);
            // Ẩn hẳn dòng "Điện thoại" (không chỉ để trống sau dấu ":") khi tên khách hàng đã bị gõ
            // đè khác tên thật — customerPhone truyền vào null trong trường hợp đó (xem ShowPrintPreview).
            if (!string.IsNullOrWhiteSpace(customerPhone))
                content.Add(new Paragraph(new Run($"Điện thoại: {customerPhone}")) { FontSize = CustomerInfoFontSize, Margin = new Thickness(0, 0, 0, CustomerInfoLineGap) });
            content.Add(new Paragraph(new Run($"Địa chỉ: {customerAddress}")) { FontSize = CustomerInfoFontSize, Margin = new Thickness(0, 0, 0, CustomerInfoLineGap) });
            // "PT giao hàng"/"PT thanh toán": dùng bảng 2 cột cố định thay vì nối chuỗi với khoảng
            // trắng cứng — trước đây vị trí "PT thanh toán" bị xô lệch tuỳ độ dài DeliveryMethod.
            var deliveryPaymentTable = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 8) };
            deliveryPaymentTable.Columns.Add(new TableColumn { Width = new GridLength(251) });
            deliveryPaymentTable.Columns.Add(new TableColumn { Width = new GridLength(252) });
            var deliveryPaymentRow = new TableRow();
            deliveryPaymentRow.Cells.Add(new TableCell(new Paragraph(new Run($"PT giao hàng: {order.DeliveryMethod}")) { FontSize = CustomerInfoFontSize }));
            deliveryPaymentRow.Cells.Add(new TableCell(new Paragraph(new Run($"PT thanh toán: {order.PaymentMethod}")) { FontSize = CustomerInfoFontSize }));
            var deliveryPaymentGroup = new TableRowGroup();
            deliveryPaymentGroup.Rows.Add(deliveryPaymentRow);
            deliveryPaymentTable.RowGroups.Add(deliveryPaymentGroup);
            content.Add(deliveryPaymentTable);
        }

        // Line items table
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        foreach (var width in ProductTableColumnWidths)
            table.Columns.Add(new TableColumn { Width = new GridLength(width) });

        var rowGroup = new TableRowGroup();
        // Tờ chỉ còn dòng tổng/ghi chú (không còn dòng hàng) thì không lặp hàng tiêu đề cột.
        if (includeHeaderRow)
            rowGroup.Rows.Add(HeaderRow("STT", "TÊN SẢN PHẨM", "SL", "ĐƠN GIÁ", "CK (%)", "THÀNH TIỀN"));

        foreach (var row in rows) rowGroup.Rows.Add(row());
        NormalizeTableLines(rowGroup);

        table.RowGroups.Add(rowGroup);
        if (rowGroup.Rows.Count > 0) content.Add(table);
        if (!isLast) return content;

        content.Add(new Paragraph(new Run($"Ngày {order.DocumentDate.Day:D2} Tháng {order.DocumentDate.Month:D2} Năm {order.DocumentDate.Year}"))
        {
            TextAlignment = TextAlignment.Right,
            FontSize      = 14,
            Margin        = new Thickness(0, 6, 0, 0),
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
        content.Add(signTable);

        return content;
    }

    // Các dòng cuối bảng sau dòng hàng: Cộng tiền hàng / Thuế / (Trừ cọc) / Tổng thanh toán / Ghi chú.
    // Mỗi phần tử tạo TableRow mới (đo thử trang nhiều lần, TableRow không dùng chung được).
    private static List<Func<TableRow>> TailRows(SalesOrderResponseDto order)
    {
        var rows = new List<Func<TableRow>>();

        // Dòng tổng + Ghi chú là các hàng cuối của CÙNG bảng sản phẩm (ColumnSpan) thay vì Table riêng,
        // để mép các hàng liền nhau, không có khoảng cách/border đôi.
        //
        // Dòng Trừ cọc là 1 SalesOrderLine bình thường (Thành tiền âm) nên order.TotalAmount +
        // order.TotalTaxAmount đã bao gồm khoản trừ — không cần trừ thêm gì ở đây.
        var netGrandTotal = order.TotalAmount + order.TotalTaxAmount;

        // 2026-12-29: số trừ cọc đã gồm cả tiền hàng + thuế, nên không in trong bảng sản phẩm mà
        // tách thành dòng "Trừ cọc" riêng nằm dưới dòng thuế. "Cộng tiền hàng" chỉ còn tiền hàng.
        var depositDeduction = order.Lines.Where(IsDepositDeductionLine).Sum(l => l.Amount);
        var goodsAmount = order.TotalAmount - depositDeduction;

        // Đơn có nhiều mức thuế thì liệt kê hết ("8%, 10%"); không dòng nào chịu thuế thì để trống.
        var taxRates = string.Join(", ", order.Lines
            .Where(l => !l.IsPromotion && !l.IsDepositProduct && l.TaxRate != 0m && l.Amount != 0m)
            .Select(l => l.TaxRate)
            .Distinct()
            .OrderBy(r => r)
            .Select(r => $"{r.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN"))}%"));

        // 2026-12-13 (theo mẫu hoá đơn GTGT người dùng gửi): Cộng tiền hàng / Thuế suất + Tiền thuế /
        // Tổng cộng tiền thanh toán.
        rows.Add(() => TotalRow("Cộng tiền hàng", goodsAmount));
        rows.Add(() => TaxRow(taxRates, order.TotalTaxAmount));
        if (depositDeduction != 0m)
            rows.Add(() => DepositDeductionTotalRow(depositDeduction));
        // 2026-12-30: nhãn tổng thanh toán viết hoa + đậm, cỡ lớn hơn các dòng tổng khác cho nổi bật.
        rows.Add(() => TotalRow("TỔNG CỘNG TIỀN THANH TOÁN", netGrandTotal, emphasize: true));

        // Ghi chú đơn hàng — always rendered as a bordered row, empty or not.
        // 2026-12-14: in đậm lại nhãn "GHI CHÚ ĐƠN HÀNG" theo yêu cầu.
        rows.Add(() =>
        {
            var notePara = new Paragraph { Margin = new Thickness(0) };
            notePara.Inlines.Add(new Bold(new Run("GHI CHÚ ĐƠN HÀNG: ")));
            notePara.Inlines.Add(new Run(order.Notes ?? string.Empty));
            var noteRow = new TableRow();
            noteRow.Cells.Add(new TableCell(notePara)
            {
                ColumnSpan      = ProductTableColumnWidths.Length,
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
                Padding         = new Thickness(6, 4, 6, 4),
            });
            return noteRow;
        });

        return rows;
    }

    // Mỗi phần tử tạo ra 1 TableRow mới (TableRow không dùng chung được giữa các document đo thử).
    private static List<Func<TableRow>> ProductRows(SalesOrderResponseDto order)
    {
        var rows = new List<Func<TableRow>>();

        // 2026-12-15 (khớp MISA): đơn CHỈ có hàng khuyến mại thì ghi chú in 1 lần ở dòng cuối; đơn vừa
        // khuyến mại vừa có tiền thì ghi chú đi kèm từng dòng khuyến mại để phân biệt.
        // Dòng Trừ cọc không in trong bảng (đã chuyển xuống dòng tổng "Trừ cọc"), STT đánh liền mạch.
        var lines = order.Lines.Where(l => !IsDepositDeductionLine(l)).ToList();
        var isPromotionOnly = lines.Count > 0 && lines.All(l => l.IsPromotion);

        int stt = 1;
        foreach (var line in lines)
        {
            var no = FormatStt(stt++);

            // Hàng khuyến mại: không hiển thị Đơn giá/CK/Thành tiền (đều = 0).
            if (line.IsPromotion)
            {
                rows.Add(() => DataRow(
                    no,
                    isPromotionOnly ? line.ProductName : $"{line.ProductName} {PromotionNote}",
                    line.Quantity.ToString(),
                    "", "", ""));
                continue;
            }

            // Đơn giá đã xoá (= 0) và Thành tiền = 0: để trống Đơn giá/CK/Thành tiền
            // thay vì in hàng loạt số 0 gây rối — giữ lại tên + SL. Dòng Đặt cọc (Thành tiền
            // nhập tay ≠ 0) không rơi vào nhánh này.
            if (line.UnitPrice == 0m && line.Amount == 0m)
            {
                rows.Add(() => DataRow(no, line.ProductName, line.Quantity.ToString(), "", "", ""));
                continue;
            }

            // Dòng "Đặt cọc" (sản phẩm IsDepositProduct): Đơn giá/CK vô nghĩa (số tiền
            // cọc nhập tay qua Thành tiền thủ công, không phải Quantity × UnitPrice) — để trống
            // giống cách dòng khuyến mại ẩn các cột không áp dụng.
            rows.Add(() => DataRow(
                no,
                line.ProductName,
                line.Quantity.ToString(),
                line.IsDepositProduct ? "" : FormatMoney(line.UnitPrice),
                // "35%", "40%" — không in ",00"; giữ phần lẻ nếu có (vd "37,5%"). CK 0% thì để trống.
                line.IsDepositProduct || line.DiscountRate == 0m ? "" : $"{line.DiscountRate.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN"))}%",
                FormatMoney(line.Amount)));
        }

        if (isPromotionOnly)
            rows.Add(() => DataRow("", PromotionNote, "", "", "", ""));

        return rows;
    }

    private const double TotalLabelFontSize = 12;
    private const double TotalValueFontSize = 14;

    private const double GrandTotalLabelFontSize = 13;

    private static Paragraph TotalLabel(string label, TextAlignment alignment, bool emphasize = false)
    {
        var para = new Paragraph
        {
            TextAlignment = alignment,
            FontSize      = emphasize ? GrandTotalLabelFontSize : TotalLabelFontSize,
            Margin        = new Thickness(0),
        };
        para.Inlines.Add(new Bold(new Run($"{label}:")));
        return para;
    }

    private static TableCell BorderedCell(Paragraph para, int columnSpan, Thickness border) => new(para)
    {
        ColumnSpan      = columnSpan,
        BorderBrush     = Brushes.Black,
        BorderThickness = border,
        Padding         = new Thickness(3, 4, 3, 4),
    };

    private static TableCell TotalValueCell(decimal value) => BorderedCell(
        new Paragraph(new Bold(new Run(FormatMoney(value))))
        {
            TextAlignment = TextAlignment.Right,
            FontSize      = TotalValueFontSize,
            Margin        = new Thickness(0),
        },
        1, new Thickness(0.5));

    private static TableRow TotalRow(string label, decimal value, bool emphasize = false)
    {
        var row = new TableRow();
        row.Cells.Add(BorderedCell(TotalLabel(label, TextAlignment.Right, emphasize),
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
                Padding         = new Thickness(1, 4, 1, 4),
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
                Padding         = new Thickness(1, 4, isMoneyColumn ? 3 : 1, 4),
                BorderBrush     = Brushes.Black,
                BorderThickness = new Thickness(0.5),
            };
            if (i == ProductNameColumnIndex) cell.ColumnSpan = ProductNameColumnSpan;
            row.Cells.Add(cell);
        }
        return row;
    }

    // Dòng Trừ cọc = sản phẩm cọc có Thành tiền âm (khác dòng "Đặt cọc" Thành tiền dương).
    private static bool IsDepositDeductionLine(SalesOrderLineDto line) =>
        !line.IsPromotion && line.IsDepositProduct && line.Amount < 0m;

    // Dòng tổng "Trừ cọc" ngay dưới dòng thuế: số in dạng "(12.312.000)" đỏ như dòng trừ cọc cũ.
    private static TableRow DepositDeductionTotalRow(decimal amount)
    {
        var row = new TableRow();
        row.Cells.Add(BorderedCell(TotalLabel("Trừ cọc", TextAlignment.Right),
            ProductTableColumnWidths.Length - 1, new Thickness(0.5)));
        row.Cells.Add(BorderedCell(
            new Paragraph(new Bold(new Run($"({FormatMoney(Math.Abs(amount))})") { Foreground = Brushes.Red }))
            {
                TextAlignment = TextAlignment.Right,
                FontSize      = TotalValueFontSize,
                Margin        = new Thickness(0),
            },
            1, new Thickness(0.5)));
        return row;
    }

    // 2026-12-29: nét kẻ bảng không đều (có đường đậm, có đường mờ/mất). Hai nguyên nhân:
    //  (1) mỗi ô tự vẽ viền 0,5 và FlowDocument KHÔNG gộp viền ô kề nhau → đường giữa các ô dày 1,0
    //      còn đường ngoài cùng chỉ 0,5;
    //  (2) chiều cao dòng lẻ (line height tự tính ≈17,29) nên đường kẻ rơi vào nửa điểm ảnh → bị mờ.
    // Chuẩn hoá lại sau khi dựng xong các dòng: mỗi đường chỉ do MỘT ô vẽ (phải/dưới của ô, cộng
    // trái của ô đầu dòng và trên của dòng đầu bảng), cùng độ dày LineThickness; line height của mọi
    // đoạn trong ô là số nguyên nên các đường kẻ luôn nằm trên ranh giới điểm ảnh.
    private const double LineThickness = 1.0;
    // Segoe UI: line spacing = 1,33 × cỡ chữ.
    private const double LineSpacingFactor = 1.33;

    private static void NormalizeTableLines(TableRowGroup group)
    {
        for (var r = 0; r < group.Rows.Count; r++)
        {
            var cells = group.Rows[r].Cells;
            for (var c = 0; c < cells.Count; c++)
            {
                var cell = cells[c];
                var b    = cell.BorderThickness;
                // Ô bên trái đã vẽ đường phải → ô này không vẽ trùng đường trái (trừ khi ô kia không có đường phải).
                var leftDrawnByNeighbour = c > 0 && cells[c - 1].BorderThickness.Right > 0;
                cell.BorderThickness = new Thickness(
                    left:   b.Left   > 0 && !leftDrawnByNeighbour ? LineThickness : 0,
                    top:    b.Top    > 0 && r == 0                ? LineThickness : 0,
                    right:  b.Right  > 0                          ? LineThickness : 0,
                    bottom: b.Bottom > 0                          ? LineThickness : 0);

                foreach (var block in cell.Blocks)
                {
                    if (block is not Paragraph para) continue;
                    var fontSize = para.ReadLocalValue(TextElement.FontSizeProperty) is double local
                        ? local
                        : InvoiceBaseFontSize;
                    para.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
                    para.LineHeight           = Math.Round(fontSize * LineSpacingFactor);
                }
            }
        }
    }

    private static string FormatMoney(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
}
