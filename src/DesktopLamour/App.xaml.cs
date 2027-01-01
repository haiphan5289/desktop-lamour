// App.xaml.cs
// Copyright © 2026 DesktopLamour. All rights reserved.

using DesktopLamour.Core.Http;
using DesktopLamour.Core.Navigation;
using DesktopLamour.Core.Storage;
using DesktopLamour.Features.Authentication;
using DesktopLamour.Features.HomePage;
using DesktopLamour.Features.Realtime;
using DesktopLamour.MainWindow;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace DesktopLamour;

public partial class App : Application
{
    private IServiceProvider _serviceProvider = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        ApplyTextDefaults();

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        var serverUrl = config["ServerUrl"] ?? "http://localhost:5282";

        // 2026-12-31: tự cập nhật theo máy chủ TRƯỚC khi mở màn đăng nhập (xem ClientUpdater).
        // Trong lúc kiểm tra, đóng cửa sổ "Đang cập nhật" không được làm tắt app.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (await Core.Update.ClientUpdater.TryUpdateAsync(serverUrl))
        {
            Shutdown();
            return;
        }

        var services = new ServiceCollection();
        ConfigureServices(services, serverUrl);
        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow.MainWindow>();
        mainWindow.Show();
        ShutdownMode = ShutdownMode.OnLastWindowClose;
    }

    // 2026-11-15: chữ toàn app "mờ, nhạt". Style ngầm định TargetType=Window trong App.xaml KHÔNG áp
    // cho các cửa sổ kế thừa (MainWindow và ~28 popup đều là lớp con của Window — WPF chỉ khớp implicit
    // style theo đúng kiểu, không theo lớp cha) nên TextFormattingMode=Display của 2026-09-13 thực tế
    // chưa từng có hiệu lực. Áp thẳng lên từng Window khi nó hiện ra; cả 2 thuộc tính đều kế thừa xuống
    // mọi control con (kể cả popup/dropdown nằm trong cây logic của cửa sổ). Chỉ gán lên Window nên
    // control nào đặt FontWeight/FontSize riêng vẫn giữ giá trị riêng.
    private static void ApplyTextDefaults()
    {
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) =>
            {
                if (sender is not Window w) return;
                System.Windows.Media.TextOptions.SetTextFormattingMode(w, System.Windows.Media.TextFormattingMode.Display);
                System.Windows.Media.TextOptions.SetTextRenderingMode(w, System.Windows.Media.TextRenderingMode.ClearType);
                // Segoe UI chỉ có Normal/SemiBold — SemiBold là mức đậm "vừa" duy nhất.
                w.SetValue(System.Windows.Documents.TextElement.FontWeightProperty, FontWeights.SemiBold);
            }));
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var msg = $"[{DateTime.Now:HH:mm:ss}] DISPATCHER EXCEPTION\n{e.Exception}\n\n";
        File.AppendAllText(@"C:\crash_log.txt", msg);
        MessageBox.Show($"Lỗi: {e.Exception.Message}\n\nXem chi tiết tại C:\\crash_log.txt",
                        "Lỗi ứng dụng", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        var msg = $"[{DateTime.Now:HH:mm:ss}] UNOBSERVED TASK EXCEPTION\n{e.Exception}\n\n";
        File.AppendAllText(@"C:\crash_log.txt", msg);
        e.SetObserved();
    }

    private static void ConfigureServices(IServiceCollection services, string serverUrl)
    {
        // Logging
        services.AddLogging(builder => builder.AddConsole());

        // Core
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IAuthTokenStorage, InMemoryAuthTokenStorage>();

        // 401 chung cho MỌI HttpClient (typed client của mọi module) — xem UnauthorizedResponseHandler.
        services.AddTransient<UnauthorizedResponseHandler>();
        services.ConfigureHttpClientDefaults(b => b.AddHttpMessageHandler<UnauthorizedResponseHandler>());
        services.AddTransient<StockChangeCacheInvalidationHandler>();
        services.ConfigureHttpClientDefaults(b => b.AddHttpMessageHandler<StockChangeCacheInvalidationHandler>());

        // Windows
        services.AddTransient<MainWindow.MainWindow>();
        services.AddTransient<MainWindowViewModel>();

        // Feature modules
        services.AddAuthenticationModule(serverUrl);
        services.AddHomeModule(serverUrl);
        services.AddRealtimeModule(serverUrl);
    }
}
