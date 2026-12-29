// Copyright © 2026 DesktopLamour. All rights reserved.
using System.Collections.Concurrent;

namespace DesktopLamour.Shared.Services;

public sealed class DateRangeFilterStore : IDateRangeFilterStore
{
    private readonly ConcurrentDictionary<string, DateRangeFilterState> _states = new();

    public DateRangeFilterState? Get(string key) => _states.TryGetValue(key, out var state) ? state : null;

    public void Set(string key, DateRangeFilterState state) => _states[key] = state;
}
