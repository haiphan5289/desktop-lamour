// Copyright © 2026 DesktopLamour. All rights reserved.
using System.IO;
using System.Text.Json;

namespace DesktopLamour.Shared.Helpers;

/// <summary>
/// Nhớ cột nào người dùng tích hiện/ẩn ở menu chuột phải tiêu đề cột của báo cáo (giống MISA).
/// Lưu theo từng máy, từng loại báo cáo, vào
/// <c>%LocalAppData%\DesktopLamour\report-columns.json</c> — giữ nguyên khi tắt/mở lại app và khi
/// giải nén bản cập nhật đè lên thư mục app.
/// </summary>
public static class ReportColumnPreferences
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DesktopLamour", "report-columns.json");

    // reportKey → (columnKey → hiện?) — chỉ chứa cột người dùng đã từng tích/bỏ tích.
    private static Dictionary<string, Dictionary<string, bool>>? _cache;

    private static Dictionary<string, Dictionary<string, bool>> Load()
    {
        if (_cache is not null) return _cache;
        try
        {
            _cache = File.Exists(FilePath)
                ? JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, bool>>>(File.ReadAllText(FilePath))
                : null;
        }
        catch (Exception)
        {
            // File hỏng/không đọc được — coi như chưa tích gì, dùng mặc định.
            _cache = null;
        }
        return _cache ??= new();
    }

    public static bool IsVisible(string reportKey, string columnKey, bool defaultVisible) =>
        Load().TryGetValue(reportKey, out var columns) && columns.TryGetValue(columnKey, out var visible)
            ? visible
            : defaultVisible;

    public static void SetVisible(string reportKey, string columnKey, bool visible)
    {
        var all = Load();
        if (!all.TryGetValue(reportKey, out var columns))
            all[reportKey] = columns = new();
        columns[columnKey] = visible;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception)
        {
            // Không ghi được (ổ đầy/quyền) — lựa chọn vẫn áp dụng tới khi tắt app.
        }
    }
}
