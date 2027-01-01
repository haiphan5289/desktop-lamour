// Copyright © 2026 DesktopLamour. All rights reserved.
namespace DesktopLamour.Features.HomePage.Sales.Domain.Models;

// 1 cột đang hiện trên lưới báo cáo, theo đúng thứ tự hiển thị — dùng để Xuất khẩu Excel / In ra
// đúng bộ cột người dùng đang xem. PropertyPath = tên property của dòng (binding path của cột).
// Width = độ rộng cột trên lưới (0 = không rõ), bản in chia độ rộng theo tỉ lệ này.
public sealed record ReportExportColumn(string Header, string PropertyPath, double Width = 0);
