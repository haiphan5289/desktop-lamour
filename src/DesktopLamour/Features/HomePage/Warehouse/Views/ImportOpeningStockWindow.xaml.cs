// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Windows;
using DesktopLamour.Features.HomePage.Warehouse.ViewModels;

namespace DesktopLamour.Features.HomePage.Warehouse.Views;

public partial class ImportOpeningStockWindow : Window
{
    public ImportOpeningStockViewModel ViewModel { get; }

    public ImportOpeningStockWindow(ImportOpeningStockViewModel viewModel)
    {
        InitializeComponent();
        ViewModel   = viewModel;
        DataContext = viewModel;
        // Không cho đóng khi đang ghi — tránh tưởng là đã hủy trong khi máy chủ vẫn chạy.
        Closing += (_, e) => e.Cancel = viewModel.IsBusy;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
