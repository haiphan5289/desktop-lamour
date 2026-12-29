// Copyright © 2026 DesktopLamour. All rights reserved.
using DesktopLamour.Features.HomePage.ProductList.ViewModels;
using System.Windows.Controls;

namespace DesktopLamour.Features.HomePage.ProductList.Views;

public partial class ProductListView : UserControl
{
    public ProductListView(ProductListViewModel viewModel)
    {
        InitializeComponent();
        DesktopLamour.Shared.Helpers.DataGridFooterSync.Attach(ProductsGrid, FooterScroll);
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.LoadProductsCommand.ExecuteAsync(null);
    }
}
