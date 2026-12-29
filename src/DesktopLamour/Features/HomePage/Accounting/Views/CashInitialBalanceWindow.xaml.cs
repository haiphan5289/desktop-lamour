// Copyright © 2026 DesktopLamour. All rights reserved.
using System.ComponentModel;
using System.Windows;
using DesktopLamour.Features.HomePage.Accounting.ViewModels;

namespace DesktopLamour.Features.HomePage.Accounting.Views;

public partial class CashInitialBalanceWindow : Window
{
    private readonly CashInitialBalanceViewModel _viewModel;

    public CashInitialBalanceWindow(CashInitialBalanceViewModel viewModel)
    {
        InitializeComponent();
        _viewModel  = viewModel;
        DataContext = viewModel;

        Loaded += async (_, _) =>
        {
            await viewModel.LoadCommand.ExecuteAsync(null);
            AmountField.InputBox.Focus();
        };
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CashInitialBalanceViewModel.DialogResult)) return;
        if (_viewModel.DialogResult is not { } result) return;
        DialogResult = result;
        Close();
    }
}
