// UpdateNotifier.cs
// Copyright © 2026 DesktopLamour. All rights reserved.

using System.Windows;
using System.Windows.Controls;
using DesktopLamour.Shared.Controls;

namespace DesktopLamour.Core.Update;

/// <summary>
/// Popup "Có phiên bản mới" khi app ĐANG MỞ (2027-01-01). Lúc mở app thì ClientUpdater đã bắt buộc
/// cập nhật; lớp này lo phần máy chủ có bản mới trong lúc app đang chạy.
/// </summary>
public interface IUpdateNotifier
{
    /// <summary>BE báo qua SignalR "ClientUpdateAvailable" (gọi từ thread bất kỳ).</summary>
    void OnUpdateAvailable(string? version);

    /// <summary>Hỏi máy chủ 1 lần — gọi khi vừa kết nối / kết nối lại realtime, phòng lỡ thông báo lúc rớt mạng.</summary>
    Task CheckServerAsync();
}

/// <summary>
/// <list type="bullet">
/// <item>Bản chạy thử (không có version.txt) → không bao giờ hiện popup.</item>
/// <item>"Để sau" → không hỏi lại bản đó trong phiên này; lần mở app kế tiếp vẫn tự cập nhật.</item>
/// <item>"Cập nhật ngay" → đóng các cửa sổ con TRƯỚC (form có dữ liệu chưa lưu tự hỏi "đóng không?";
/// người dùng chọn giữ lại → huỷ cập nhật, không mất dữ liệu), rồi khoá cửa sổ chính, tải gói
/// (ClientUpdater.InstallAsync) và tắt app; script chép đè rồi mở lại app. Lỗi thì mở khoá, chạy tiếp
/// bản hiện tại. Không đóng trước mà gọi Shutdown() thẳng thì WPF bỏ qua Cancel của form → mất dữ liệu.</item>
/// <item>Kết nối realtime có thể đứt hẳn (hết hạn đăng nhập, mất mạng lâu) → tự hỏi máy chủ mỗi
/// 30 phút làm lưới an toàn.</item>
/// <item>Enter/Esc = "Để sau": popup có thể bật lên lúc thu ngân đang gõ, không được để phím Enter
/// lỡ tay làm tắt app.</item>
/// </list>
/// </summary>
public sealed class UpdateNotifier : IUpdateNotifier
{
    private readonly string _serverUrl;
    private readonly HashSet<string> _dismissed = new(StringComparer.Ordinal);
    private bool _busy; // popup đang hiện hoặc đang cập nhật — chỉ đọc/ghi trên UI thread
    private readonly Timer? _periodicCheck;

    private static readonly TimeSpan PeriodicCheckInterval = TimeSpan.FromMinutes(30);

    public UpdateNotifier(string serverUrl)
    {
        _serverUrl = serverUrl;
        // Bản chạy thử không bao giờ cập nhật → khỏi hỏi máy chủ định kỳ.
        if (!string.IsNullOrEmpty(ClientUpdater.CurrentVersion))
            _periodicCheck = new Timer(_ => _ = CheckServerAsync(), null, PeriodicCheckInterval, PeriodicCheckInterval);
    }

    public void OnUpdateAvailable(string? version)
    {
        if (!ClientUpdater.IsNewerThanCurrent(version)) return;
        RunOnUi(() => _ = PromptAsync());
    }

    public async Task CheckServerAsync()
    {
        var latest = await ClientUpdater.GetNewerVersionAsync(_serverUrl);
        if (latest is not null) RunOnUi(() => _ = PromptAsync());
    }

    private static void RunOnUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted) return;
        dispatcher.InvokeAsync(action);
    }

    // Luôn hỏi lại máy chủ ngay trước khi hiện: thông báo SignalR chỉ có số phiên bản, và trong lúc
    // chờ có thể đã có bản mới hơn nữa — cập nhật theo đúng gói (version + sha256) máy chủ đang phát.
    private async Task PromptAsync()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var latest = await ClientUpdater.GetNewerVersionAsync(_serverUrl);
            if (latest is null || _dismissed.Contains(latest.Version)) return;

            var owner  = ActiveWindow();
            var dialog = new UpdateAvailableWindow(ClientUpdater.FormatVersion(latest.Version));
            if (owner is not null && owner.IsVisible) dialog.Owner = owner;
            else dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;

            if (dialog.ShowDialog() != true)
            {
                _dismissed.Add(latest.Version);
                ClientUpdater.Log($"User postponed update {latest.Version}");
                return;
            }

            ClientUpdater.Log($"User chose update now -> {latest.Version}");
            if (!CloseChildWindows())
            {
                // Không thêm vào _dismissed: lưu xong thì lần hỏi sau (kết nối lại / 30 phút) vẫn mời cập nhật.
                ClientUpdater.Log($"Update {latest.Version} cancelled: a window refused to close");
                MessageBox.Show(
                    "Đã huỷ cập nhật vì còn cửa sổ chưa đóng.\n\n" +
                    "Lưu chứng từ đang nhập rồi tắt app, mở lại — app sẽ tự cập nhật.",
                    "Cập nhật", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var windows = Application.Current.Windows.OfType<Window>().Where(w => w.IsEnabled).ToList();
            foreach (var w in windows) w.IsEnabled = false; // đang tải thì không cho nhập tiếp
            var installing = false;
            try
            {
                installing = await ClientUpdater.InstallAsync(_serverUrl, latest);
            }
            finally
            {
                if (!installing) foreach (var w in windows) w.IsEnabled = true;
            }

            if (installing) Application.Current.Shutdown();
            else _dismissed.Add(latest.Version); // lỗi đã được báo — không hỏi lại bản này trong phiên
        }
        catch (Exception ex)
        {
            ClientUpdater.Log($"Update prompt failed: {ex}");
        }
        finally
        {
            _busy = false;
        }
    }

    /// <summary>
    /// Đóng mọi cửa sổ trừ cửa sổ chính (cửa sổ con trước cửa sổ cha) bằng Close() thường — khác
    /// Application.Shutdown(), Close() tôn trọng e.Cancel của form có dữ liệu chưa lưu.
    /// true = không còn cửa sổ con nào đang hiện.
    /// </summary>
    private static bool CloseChildWindows()
    {
        var main = Application.Current.MainWindow;
        static int Depth(Window w) { var d = 0; for (var o = w.Owner; o is not null; o = o.Owner) d++; return d; }

        foreach (var w in Application.Current.Windows.OfType<Window>()
                     .Where(w => !ReferenceEquals(w, main) && w.IsVisible)
                     .OrderByDescending(Depth)
                     .ToList())
        {
            // Cửa sổ đang giữa OnClosing (đang hiện hộp "đóng không?") thì Close() ném
            // InvalidOperationException → coi như chưa đóng; vòng kiểm tra dưới sẽ huỷ cập nhật + báo.
            try { if (w.IsLoaded) w.Close(); }
            catch (InvalidOperationException) { }
        }

        return !Application.Current.Windows.OfType<Window>().Any(w => !ReferenceEquals(w, main) && w.IsVisible);
    }

    private static Window? ActiveWindow()
        => Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
           ?? Application.Current.MainWindow;
}

/// <summary>Popup 2 nút "Cập nhật ngay" / "Để sau". DialogResult true = cập nhật ngay.</summary>
internal sealed class UpdateAvailableWindow : Window
{
    public UpdateAvailableWindow(string versionText)
    {
        Title                 = "Lamour — Có phiên bản mới";
        Width                 = 460;
        SizeToContent         = SizeToContent.Height;
        ResizeMode            = ResizeMode.NoResize;
        ShowInTaskbar         = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var later = new AppButton
        {
            Content   = "Để sau",
            IsDefault = true, // Enter = Để sau (xem UpdateNotifier)
            IsCancel  = true, // Esc / nút X = Để sau
            MinWidth  = 110,
            Margin    = new Thickness(0, 0, 8, 0),
        };
        var now = new AppButton { Content = "Cập nhật ngay", MinWidth = 130 };
        TrySetStyle(later, "AppButton.Secondary.Medium");
        TrySetStyle(now,   "AppButton.Primary.Medium");
        now.Click += (_, _) => DialogResult = true;

        Content = new StackPanel
        {
            Margin = new Thickness(24, 20, 24, 20),
            Children =
            {
                new TextBlock
                {
                    Text         = $"Máy chủ đã có phiên bản mới ({versionText}).",
                    FontSize     = 15,
                    FontWeight   = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                },
                new TextBlock
                {
                    Text = "Hãy LƯU chứng từ đang nhập trước khi bấm \"Cập nhật ngay\": app sẽ tự tắt, " +
                           "cập nhật rồi mở lại (khoảng 1 phút), dữ liệu chưa lưu sẽ mất.\n\n" +
                           "Chọn \"Để sau\" nếu đang bận — lần mở app kế tiếp sẽ tự cập nhật.",
                    Margin       = new Thickness(0, 10, 0, 0),
                    TextWrapping = TextWrapping.Wrap,
                },
                new StackPanel
                {
                    Orientation         = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin              = new Thickness(0, 20, 0, 0),
                    Children            = { later, now },
                },
            },
        };

        Loaded += (_, _) => later.Focus();
    }

    private static void TrySetStyle(FrameworkElement element, string key)
    {
        if (Application.Current?.TryFindResource(key) is Style style) element.Style = style;
    }
}
