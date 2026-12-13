// Copyright © 2026 DesktopLamour. All rights reserved.
using DesktopLamour.Features.HomePage.Sales.Domain.Models;
using FluentAssertions;
using Xunit;

namespace DesktopLamour.Tests.Features.Sales;

// 2026-12-02: bấm ngày 30/11 trong hộp lọc báo cáo mà ô "Kỳ báo cáo" vẫn hiện "Hôm nay" (hôm nay 01/12)
// — Match() là phần quyết định kỳ nào hiển thị lại khi người dùng tự sửa Từ/Đến ngày.
public class SalesOrderReportPeriodsTests
{
    private static readonly DateTime Today = new(2026, 12, 1);

    [Fact]
    public void Match_SingleDayYesterday_ReturnsYesterday()
        => SalesOrderReportPeriods.Match(new DateTime(2026, 11, 30), new DateTime(2026, 11, 30), Today)
            .Should().Be(SalesOrderReportPeriods.Yesterday);

    [Fact]
    public void Match_ArbitraryRange_ReturnsNull_SoCallerFallsBackToCustom()
        => SalesOrderReportPeriods.Match(new DateTime(2026, 11, 3), new DateTime(2026, 11, 9), Today)
            .Should().BeNull();

    [Fact]
    public void Match_IgnoresTimeOfDay()
        => SalesOrderReportPeriods.Match(new DateTime(2026, 11, 30, 15, 30, 0), new DateTime(2026, 11, 30, 8, 0, 0), Today)
            .Should().Be(SalesOrderReportPeriods.Yesterday);

    [Fact]
    public void Match_WholeLastMonth_ReturnsLastMonth()
        => SalesOrderReportPeriods.Match(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30), Today)
            .Should().Be(SalesOrderReportPeriods.LastMonth);

    [Fact]
    public void Match_PrefersCurrentPeriod_WhenSeveralPeriodsShareTheSameRange()
    {
        // Ngày mùng 1: "Hôm nay" và "Đầu tháng đến hiện tại" cùng là 01/12–01/12.
        var from = new DateTime(2026, 12, 1);
        SalesOrderReportPeriods.Match(from, from, Today, SalesOrderReportPeriods.MonthToDate)
            .Should().Be(SalesOrderReportPeriods.MonthToDate);
        SalesOrderReportPeriods.Match(from, from, Today)
            .Should().Be(SalesOrderReportPeriods.Today);
    }

    [Fact]
    public void Range_Custom_ReturnsNull()
        => SalesOrderReportPeriods.Range(SalesOrderReportPeriods.Custom, Today).Should().BeNull();
}
