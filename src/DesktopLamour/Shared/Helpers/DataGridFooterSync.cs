// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopLamour.Shared.Helpers;

/// <summary>
/// Giữ dòng tổng (footer) nằm đúng dưới cột của DataGrid, khớp MISA: cuộn ngang lưới thì footer
/// cuộn theo, đổi độ rộng / ẩn hiện cột thì ô tổng đổi theo.
/// <para>
/// Footer phải là <see cref="ScrollViewer"/> (thanh cuộn Hidden) chứa một <see cref="Grid"/> có
/// ColumnDefinitions cùng thứ tự với <c>grid.Columns</c>. Grid đó cần chừa lề phải lớn hơn bề rộng
/// thanh cuộn dọc của lưới, nếu không footer dừng sớm hơn lưới khi cuộn hết sang phải.
/// </para>
/// </summary>
public static class DataGridFooterSync
{
    public static void Attach(DataGrid grid, ScrollViewer footer)
    {
        if (footer.Content is not Grid cells) return;

        DrawCellBorders(grid, footer, cells);

        var offset = 0d;

        void Sync()
        {
            if (!grid.IsVisible) return;

            var count = Math.Min(grid.Columns.Count, cells.ColumnDefinitions.Count);
            for (var i = 0; i < count; i++)
            {
                var column     = grid.Columns[i];
                var definition = cells.ColumnDefinitions[i];
                var width      = column.Visibility == Visibility.Visible ? column.ActualWidth : 0;

                if (definition.MinWidth != 0) definition.MinWidth = 0;
                if (!definition.Width.IsAbsolute || Math.Abs(definition.Width.Value - width) > 0.5)
                    definition.Width = new GridLength(width);
            }

            var target = Math.Min(offset, footer.ScrollableWidth);
            if (Math.Abs(footer.HorizontalOffset - target) > 0.5)
                footer.ScrollToHorizontalOffset(target);
        }

        void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // Ô lọc (TextBox) trong tiêu đề cột cũng bắn ScrollChanged — chỉ nghe ScrollViewer của lưới.
            if (e.OriginalSource is not ScrollViewer viewer || viewer.TemplatedParent != grid) return;
            offset = e.HorizontalOffset;
            Sync();
        }

        void OnLayoutUpdated(object? sender, EventArgs e) => Sync();

        grid.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnScrollChanged));
        // LayoutUpdated bị WPF giữ tham chiếu mạnh — gỡ khi rời màn để view không bị giữ lại.
        grid.Loaded += (_, _) =>
        {
            grid.LayoutUpdated -= OnLayoutUpdated;
            grid.LayoutUpdated += OnLayoutUpdated;
        };
        grid.Unloaded += (_, _) => grid.LayoutUpdated -= OnLayoutUpdated;
    }

    // Kẻ từng ô như MISA: mỗi cột 1 vạch dọc cùng màu đường kẻ của lưới, nằm dưới số tổng.
    private static void DrawCellBorders(DataGrid grid, ScrollViewer footer, Grid cells)
    {
        // Nhãn gộp nhiều cột ("Số dòng = N", "Tổng cộng: N chứng từ") được phủ nền để vạch không gạch
        // ngang chữ; nền chỉ rộng bằng chữ nên các ô còn lại vẫn có vạch.
        var background = (footer.Parent as Border)?.Background ?? Brushes.White;
        var labels = cells.Children.OfType<FrameworkElement>().Where(c => Grid.GetColumnSpan(c) > 1).ToList();
        foreach (var label in labels)
        {
            cells.Children.Remove(label);
            var cover = new Border
            {
                Background          = background,
                Child               = label,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            };
            Grid.SetColumn(cover, Grid.GetColumn(label));
            Grid.SetColumnSpan(cover, Grid.GetColumnSpan(label));
            cells.Children.Add(cover);
        }

        for (var i = 0; i < cells.ColumnDefinitions.Count; i++)
        {
            var line = new Border { BorderThickness = new Thickness(0, 0, 1, 0), IsHitTestVisible = false };
            line.SetBinding(Border.BorderBrushProperty,
                new System.Windows.Data.Binding(nameof(DataGrid.VerticalGridLinesBrush)) { Source = grid });
            Grid.SetColumn(line, i);
            cells.Children.Insert(0, line);
        }
    }
}
