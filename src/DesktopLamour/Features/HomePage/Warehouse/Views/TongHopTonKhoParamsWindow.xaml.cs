// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Windows;

namespace DesktopLamour.Features.HomePage.Warehouse.Views;

// Hộp "Chọn tham số" của Tổng hợp tồn kho — DataContext do TongHopTonKhoViewModel gán lúc mở.
public partial class TongHopTonKhoParamsWindow : Window
{
    public TongHopTonKhoParamsWindow() => InitializeComponent();

    // Chỉ đóng hộp (Đồng ý) khi đã chọn đủ — thiếu thì báo lỗi và giữ hộp mở để chọn tiếp.
    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        var error = (DataContext as ViewModels.TongHopTonKhoViewModel)?.ValidateParams();
        if (error is not null)
        {
            MessageBox.Show(error, "Chưa chọn đủ tham số", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
    }
    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
