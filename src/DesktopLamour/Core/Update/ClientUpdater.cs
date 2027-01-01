// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace DesktopLamour.Core.Update;

/// <summary>
/// App tự cập nhật theo máy chủ (2026-12-31). Khi mở app:
/// <list type="number">
/// <item>Đọc phiên bản đang chạy từ <c>version.txt</c> cạnh exe (script đóng gói ghi, dạng
/// yyyyMMddHHmmss). Không có file này = bản chạy thử bằng <c>dotnet run/watch</c> → bỏ qua.</item>
/// <item>Hỏi máy chủ <c>GET /api/v1/client-update/latest</c>. Máy chủ có bản MỚI HƠN thì bắt buộc
/// cập nhật: tải zip, kiểm SHA-256, giải nén ra thư mục tạm.</item>
/// <item>Chạy 1 script PowerShell ẩn: đợi app tắt → chép đè thư mục cài (bỏ qua
/// <c>appsettings.json</c> để giữ địa chỉ máy chủ của từng máy) → mở lại app.</item>
/// </list>
/// Lỗi mạng/máy chủ chưa có gói → mở app bình thường, không chặn người dùng.
/// </summary>
public static class ClientUpdater
{
    private const string VersionFileName = "version.txt";
    private const string ExeName         = "DesktopLamour.exe";

    private static readonly string LocalDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DesktopLamour");
    private static readonly string LogPath     = Path.Combine(LocalDir, "update.log");
    private static readonly string AttemptPath = Path.Combine(LocalDir, "update-attempt.txt");

    public static string? CurrentVersion
    {
        get
        {
            try
            {
                var path = Path.Combine(AppContext.BaseDirectory, VersionFileName);
                return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
            }
            catch (IOException) { return null; }
        }
    }

    /// <summary>Thông tin gói mới nhất trên máy chủ (GET /api/v1/client-update/latest).</summary>
    public sealed class LatestInfo
    {
        [JsonPropertyName("version")]    public string Version   { get; set; } = "";
        [JsonPropertyName("size_bytes")] public long   SizeBytes { get; set; }
        [JsonPropertyName("sha256")]     public string Sha256    { get; set; } = "";
    }

    /// <summary>
    /// Phiên bản <paramref name="version"/> có mới hơn bản đang chạy không. Bản chạy thử (không có
    /// version.txt) luôn false. Cùng độ dài yyyyMMddHHmmss → so chuỗi = so thời gian; không hạ cấp.
    /// </summary>
    public static bool IsNewerThanCurrent(string? version)
    {
        var current = CurrentVersion;
        return !string.IsNullOrEmpty(current) && !string.IsNullOrWhiteSpace(version)
            && string.CompareOrdinal(version, current) > 0;
    }

    /// <summary>"20270101143000" → "01/01/2027 14:30" để hiện cho người dùng; không đúng dạng thì giữ nguyên.</summary>
    public static string FormatVersion(string version)
        => DateTime.TryParseExact(version, "yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture,
               System.Globalization.DateTimeStyles.None, out var at)
            ? at.ToString("dd/MM/yyyy HH:mm")
            : version;

    /// <summary>
    /// Hỏi máy chủ gói mới nhất; trả về khi MỚI HƠN bản đang chạy, ngược lại (kể cả lỗi mạng,
    /// 204 chưa có gói, bản chạy thử) trả null.
    /// </summary>
    public static async Task<LatestInfo?> GetNewerVersionAsync(string serverUrl, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(CurrentVersion)) return null; // bản chạy thử, không tự cập nhật

        try
        {
            using var http = new HttpClient { BaseAddress = new Uri(serverUrl), Timeout = TimeSpan.FromSeconds(5) };
            using var response = await http.GetAsync("/api/v1/client-update/latest", ct);
            if (response.StatusCode != System.Net.HttpStatusCode.OK) return null; // 204: máy chủ chưa có gói
            var latest = await response.Content.ReadFromJsonAsync<LatestInfo>(cancellationToken: ct);
            return latest is not null && IsNewerThanCurrent(latest.Version) ? latest : null;
        }
        catch (Exception ex)
        {
            // Không kết nối được máy chủ — để màn đăng nhập báo lỗi kết nối như bình thường.
            Log($"Check failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Lúc mở app: máy chủ có bản mới hơn thì bắt buộc cập nhật.
    /// true = đã chuẩn bị xong và chạy script cập nhật → App phải Shutdown() ngay để script chép đè.
    /// </summary>
    public static async Task<bool> TryUpdateAsync(string serverUrl)
    {
        var latest = await GetNewerVersionAsync(serverUrl);
        return latest is not null && await InstallAsync(serverUrl, latest);
    }

    /// <summary>
    /// Tải + kiểm + giải nén gói <paramref name="latest"/> rồi chạy script chép đè. Dùng chung cho lúc mở
    /// app và nút "Cập nhật ngay" của popup khi app đang mở.
    /// true = script đã chạy → người gọi phải Shutdown() ngay. false = không cập nhật (đã báo lỗi nếu có).
    /// </summary>
    public static async Task<bool> InstallAsync(string serverUrl, LatestInfo latest)
    {
        var current = CurrentVersion ?? "";

        // Chống lặp: vừa thử cập nhật đúng bản này trong 10 phút mà mở lên vẫn là bản cũ → có lỗi
        // khi chép đè (quyền, file bị khoá...). Mở app bản hiện tại thay vì cập nhật mãi.
        if (RecentlyAttempted(latest.Version))
        {
            Log($"Skip {latest.Version}: attempted recently but still on {current}");
            MessageBox.Show(
                $"Có bản mới ({latest.Version}) nhưng lần cập nhật vừa rồi không thành công.\n" +
                $"App sẽ mở bản hiện tại. Chi tiết: {LogPath}",
                "Cập nhật", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        var appDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        if (!CanWrite(appDir))
        {
            MessageBox.Show(
                $"Có bản mới ({latest.Version}) nhưng không có quyền ghi vào thư mục cài app:\n{appDir}\n\n" +
                "Vui lòng cài bản mới bằng tay. App sẽ mở bản hiện tại.",
                "Cập nhật", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        var progress = new UpdateProgressWindow(latest.Version);
        progress.Show();
        try
        {
            var workDir = Path.Combine(Path.GetTempPath(), "LamourUpdate", latest.Version);
            if (Directory.Exists(workDir)) Directory.Delete(workDir, recursive: true);
            Directory.CreateDirectory(workDir);

            var zipPath = Path.Combine(workDir, "package.zip");
            await DownloadAsync(serverUrl, zipPath, latest.SizeBytes, progress);

            progress.SetStatus("Đang kiểm tra gói cập nhật…");
            await using (var stream = File.OpenRead(zipPath))
            {
                var sha = Convert.ToHexString(await SHA256.HashDataAsync(stream)).ToLowerInvariant();
                if (!string.Equals(sha, latest.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Gói tải về bị lỗi (sai mã kiểm tra). Thử mở lại app.");
            }

            progress.SetStatus("Đang giải nén…");
            var staging = Path.Combine(workDir, "staging");
            await Task.Run(() => ZipFile.ExtractToDirectory(zipPath, staging, overwriteFiles: true));
            if (!File.Exists(Path.Combine(staging, ExeName)))
                throw new InvalidDataException($"Gói cập nhật thiếu {ExeName}.");

            progress.SetStatus("Đang khởi động lại app…");
            LaunchInstaller(workDir, staging, appDir);
            MarkAttempt(latest.Version);
            Log($"Updating {current} -> {latest.Version}");
            return true;
        }
        catch (Exception ex)
        {
            Log($"Update to {latest.Version} failed: {ex}");
            progress.ForceClose();
            MessageBox.Show(
                $"Cập nhật bản mới ({latest.Version}) không thành công:\n{ex.Message}\n\nApp sẽ mở bản hiện tại.",
                "Cập nhật", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private static async Task DownloadAsync(string serverUrl, string target, long expectedSize, UpdateProgressWindow progress)
    {
        // Gói self-contained ~100MB — không dùng timeout 5s của bước kiểm tra.
        using var http = new HttpClient { BaseAddress = new Uri(serverUrl), Timeout = TimeSpan.FromMinutes(15) };
        using var response = await http.GetAsync("/api/v1/client-update/package", HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength ?? expectedSize;
        await using var source = await response.Content.ReadAsStreamAsync();
        await using var file   = File.Create(target);
        var buffer = new byte[81920];
        long done = 0;
        int read;
        while ((read = await source.ReadAsync(buffer)) > 0)
        {
            await file.WriteAsync(buffer.AsMemory(0, read));
            done += read;
            progress.SetProgress(done, total);
        }
    }

    // Script chạy SAU khi app tắt: chép đè bằng robocopy (bỏ qua appsettings.json), rồi mở lại app.
    // - Đợi app tắt hẳn (tối đa 5 phút). Quá hạn mà app vẫn chạy (vd đang treo ở hộp thoại) → huỷ, không
    //   chép đè lên file đang bị khoá và không mở thêm 1 app nữa.
    // - /IS /IT: chép đè cả file "trông giống" (cùng dung lượng + giờ sửa) — mặc định robocopy bỏ qua.
    // - version.txt chép SAU CÙNG và chỉ khi robocopy thành công (mã thoát < 8): chép dở (file bị khoá)
    //   thì giữ version.txt cũ → lần mở app sau thử cập nhật lại, không kẹt "số mới + DLL cũ".
    // Nội dung script phải ASCII: PowerShell 5.1 đọc file UTF-8 không BOM theo bảng mã ANSI.
    private static void LaunchInstaller(string workDir, string staging, string appDir)
    {
        var script = Path.Combine(workDir, "install.ps1");
        File.WriteAllText(script, """
            param([int]$ParentPid, [string]$Source, [string]$Target, [string]$Log)
            function Write-Log([string]$Message) {
                Add-Content -Path $Log -Value ("[{0}] {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $Message)
            }
            try { Wait-Process -Id $ParentPid -Timeout 300 -ErrorAction SilentlyContinue } catch {}
            if (Get-Process -Id $ParentPid -ErrorAction SilentlyContinue) {
                Write-Log "App still running after 5 minutes - update aborted"
                exit 1
            }
            Start-Sleep -Seconds 1
            robocopy $Source $Target /E /IS /IT /R:10 /W:1 /XF appsettings.json version.txt /NFL /NDL /NJH /NJS /NP | Out-Null
            $code = $LASTEXITCODE
            Write-Log "robocopy exit code $code"
            if ($code -lt 8) {
                try {
                    Copy-Item -LiteralPath (Join-Path $Source "version.txt") -Destination (Join-Path $Target "version.txt") -Force -ErrorAction Stop
                } catch {
                    Write-Log ("copy version.txt failed: " + $_.Exception.Message)
                }
            } else {
                Write-Log "update incomplete - old version.txt kept so the next start retries"
            }
            Start-Process -FilePath (Join-Path $Target "DesktopLamour.exe") -WorkingDirectory $Target
            """);

        var psi = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            CreateNoWindow  = true,
            WindowStyle     = ProcessWindowStyle.Hidden,
        };
        foreach (var arg in new[]
                 {
                     "-NoProfile", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden", "-File", script,
                     "-ParentPid", Environment.ProcessId.ToString(),
                     "-Source", staging, "-Target", appDir, "-Log", LogPath,
                 })
            psi.ArgumentList.Add(arg);
        Directory.CreateDirectory(LocalDir);
        Process.Start(psi);
    }

    private static bool CanWrite(string dir)
    {
        try
        {
            var probe = Path.Combine(dir, ".update-write-test");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception) { return false; }
    }

    private static bool RecentlyAttempted(string version)
    {
        try
        {
            if (!File.Exists(AttemptPath)) return false;
            var parts = File.ReadAllText(AttemptPath).Split('|');
            return parts.Length == 2 && parts[0] == version
                && DateTime.TryParse(parts[1], null, System.Globalization.DateTimeStyles.RoundtripKind, out var at)
                && DateTime.UtcNow - at < TimeSpan.FromMinutes(10);
        }
        catch (Exception) { return false; }
    }

    private static void MarkAttempt(string version)
    {
        try
        {
            Directory.CreateDirectory(LocalDir);
            File.WriteAllText(AttemptPath, $"{version}|{DateTime.UtcNow:O}");
        }
        catch (Exception) { /* không ghi được thì chỉ mất chức năng chống lặp */ }
    }

    internal static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(LocalDir);
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch (Exception) { /* log là phụ */ }
    }
}

/// <summary>Cửa sổ nhỏ "Đang cập nhật…" hiện trong lúc tải gói mới.</summary>
internal sealed class UpdateProgressWindow : Window
{
    private readonly TextBlock   _status;
    private readonly ProgressBar _bar;
    private bool _allowClose;

    public UpdateProgressWindow(string version)
    {
        Title                 = "Lamour — Cập nhật";
        Width                 = 420;
        SizeToContent         = SizeToContent.Height;
        ResizeMode            = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Topmost               = true;

        _status = new TextBlock { Text = "Đang tải bản mới…", Margin = new Thickness(0, 8, 0, 0) };
        _bar    = new ProgressBar { Height = 18, Minimum = 0, Maximum = 100, Margin = new Thickness(0, 12, 0, 0) };
        Content = new StackPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                new TextBlock { Text = $"Có phiên bản mới ({version}). App đang tự cập nhật, vui lòng đợi…", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold },
                _status,
                _bar,
            },
        };
    }

    // Không cho bấm X trong lúc tải: đóng cửa sổ thì việc tải vẫn chạy ngầm, các cửa sổ khác đang bị
    // khoá → app trông như treo rồi tự tắt. Chỉ code đóng được (ForceClose) hoặc khi app tắt.
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose) e.Cancel = true;
        base.OnClosing(e);
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    public void SetStatus(string text) => _status.Text = text;

    public void SetProgress(long done, long total)
    {
        if (total <= 0) { _bar.IsIndeterminate = true; return; }
        var percent = done * 100d / total;
        _bar.Value   = percent;
        _status.Text = $"Đang tải bản mới… {percent:0}% ({done / 1048576d:0.0} / {total / 1048576d:0.0} MB)";
    }
}
