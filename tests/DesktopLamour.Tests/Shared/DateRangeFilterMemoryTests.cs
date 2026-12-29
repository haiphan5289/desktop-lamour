// Copyright © 2026 DesktopLamour. All rights reserved.
using DesktopLamour.Shared.Services;
using Xunit;

namespace DesktopLamour.Tests.Shared;

// 2026-12-26 — "nhớ ngày đã chọn": Kỳ có sẵn → mở lại tính theo hôm nay; tự chọn ngày → giữ đúng ngày.
public class DateRangeFilterMemoryTests
{
    private const string Key = "test";

    [Fact]
    public void Recall_NothingSaved_ReturnsNull()
    {
        var store = new DateRangeFilterStore();

        Assert.Null(store.Recall(Key, StandardDatePeriods.Range));
    }

    [Fact]
    public void Remember_PresetDates_RecallsPresetRecomputedForToday()
    {
        var store = new DateRangeFilterStore();
        var today = DateTime.Today;

        store.Remember(Key, "Hôm nay", today, today, StandardDatePeriods.Range, StandardDatePeriods.Custom);
        // Kỳ có sẵn được nhớ theo tên → ngày luôn tính lại theo hôm nay khi Recall (hôm sau tự lên ngày mới).
        var saved = store.Get(Key)!;

        Assert.Equal("Hôm nay", saved.Period);
        var recalled = store.Recall(Key, StandardDatePeriods.Range)!;
        Assert.Equal(today, recalled.From);
        Assert.Equal(today, recalled.To);
    }

    [Fact]
    public void Remember_DatesEditedAwayFromPreset_KeepsExactDatesAsCustom()
    {
        var store = new DateRangeFilterStore();
        var from  = new DateTime(2026, 12, 1);
        var to    = new DateTime(2026, 12, 15);

        store.Remember(Key, "Hôm nay", from, to, StandardDatePeriods.Range, StandardDatePeriods.Custom);
        var recalled = store.Recall(Key, StandardDatePeriods.Range)!;

        Assert.Equal(StandardDatePeriods.Custom, recalled.Period);
        Assert.Equal(from, recalled.From);
        Assert.Equal(to, recalled.To);
    }

    [Fact]
    public void Remember_WithoutPeriodScreen_TodayIsImplicitAndOtherDatesStay()
    {
        var store = new DateRangeFilterStore();
        var today = DateTime.Today;

        store.Remember(Key, "Hôm nay", today, today, StandardDatePeriods.Range, customPeriod: null);
        Assert.Equal("Hôm nay", store.Get(Key)!.Period);

        store.Remember(Key, "Hôm nay", today.AddDays(-3), today, StandardDatePeriods.Range, customPeriod: null);
        var recalled = store.Recall(Key, StandardDatePeriods.Range)!;
        Assert.Null(recalled.Period);
        Assert.Equal(today.AddDays(-3), recalled.From);
    }

    [Fact]
    public void Range_ThisWeek_StartsMonday()
    {
        var range = StandardDatePeriods.Range("Tuần này", new DateTime(2026, 12, 27))!.Value;   // Chủ nhật

        Assert.Equal(new DateTime(2026, 12, 21), range.From);
        Assert.Equal(new DateTime(2026, 12, 27), range.To);
    }
}
