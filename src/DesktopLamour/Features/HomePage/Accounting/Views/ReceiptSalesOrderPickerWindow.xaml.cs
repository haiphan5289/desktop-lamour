// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Windows;
using DesktopLamour.Features.HomePage.Accounting.ViewModels;

namespace DesktopLamour.Features.HomePage.Accounting.Views;

// Popup chọn hóa đơn bán hàng cho "Tham chiếu" của Phiếu thu. ShowDialog() == true → nơi gọi
// (ReceiptViewModel.PickReferenceOrdersAsync) đọc ViewModel.SelectedItems.
public partial class ReceiptSalesOrderPickerWindow : Window
{
    public ReceiptSalesOrderPickerViewModel ViewModel { get; }

    public ReceiptSalesOrderPickerWindow(ReceiptSalesOrderPickerViewModel viewModel)
    {
        InitializeComponent();
        ViewModel   = viewModel;
        DataContext = viewModel;
        ViewModel.RequestClose += ok => { DialogResult = ok; Close(); };
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
