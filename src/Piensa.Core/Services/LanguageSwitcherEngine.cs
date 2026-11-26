using Piensa.Core.Models;

namespace Piensa.Core.Services;

public sealed record SwitchAction(
    bool CommitNow,
    KeyboardLayoutInfo TargetLayout,
    HudSnapshot Snapshot);

/// <summary>
/// Manages MRU ordering, layout filtering (minimum 2 active), immediate quick-tap switching,
/// and deferred modifier-hold selection.
/// </summary>
public sealed class LanguageSwitcherEngine
{
    private enum SessionMode
    {
        None,
        Immediate,
        DeferredHold
    }

    private readonly Dictionary<string, KeyboardLayoutInfo> _installedById = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _installedOrder = [];
    private readonly HashSet<string> _disabledIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _mruOrder = [];

    private List<KeyboardLayoutInfo>? _sessionSnapshot;
    private int _sessionHighlightIndex;
    private SessionMode _sessionMode = SessionMode.None;

    public IReadOnlyList<KeyboardLayoutInfo> InstalledLayouts =>
        _installedOrder.Select(id => _installedById[id]).ToList();

    public IReadOnlyList<KeyboardLayoutInfo> EnabledLayouts =>
        _mruOrder.Select(id => _installedById[id]).ToList();

    public IReadOnlySet<string> DisabledLayoutIds => _disabledIds;

    public bool IsHoldSessionActive => _sessionMode == SessionMode.DeferredHold;
    public bool IsSessionActive => _sessionMode != SessionMode.None;

    public IReadOnlyList<string> SyncInstalledLayouts(
        IReadOnlyList<KeyboardLayoutInfo> installed,
        string activeLayoutId,
        IEnumerable<string> disabledIds)
    {
        _installedById.Clear();
        _installedOrder.Clear();
        foreach (var layout in installed)
        {
            if (_installedById.TryAdd(layout.Id, layout))
            {
                _installedOrder.Add(layout.Id);
            }
        }

        _disabledIds.Clear();
        foreach (string id in disabledIds)
        {
            if (_installedById.ContainsKey(id))
            {
                _disabledIds.Add(id);
            }
        }

        EnforceMinimumTwoEnabled(activeLayoutId);
        RebuildMruOrder(activeLayoutId);

        return _disabledIds.ToList();
    }

    public bool CanToggleLayout(string layoutId, bool desiredEnabled)
    {
        if (desiredEnabled) return true;
        int remainingEnabled = _installedOrder.Count(id =>
            !string.Equals(id, layoutId, StringComparison.OrdinalIgnoreCase) &&
            !_disabledIds.Contains(id));
        return remainingEnabled >= 2;
    }

    public bool SetLayoutEnabled(string layoutId, bool enabled, string activeLayoutId)
    {
        if (!_installedById.ContainsKey(layoutId)) return false;
        if (!CanToggleLayout(layoutId, enabled)) return false;

        if (enabled)
        {
            _disabledIds.Remove(layoutId);
        }
        else
        {
            _disabledIds.Add(layoutId);
        }

        EndSession();
        RebuildMruOrder(activeLayoutId);
        return true;
    }

    public SwitchAction? TriggerStepImmediate()
    {
        if (_mruOrder.Count < 2) return null;

        if (_sessionMode != SessionMode.Immediate || _sessionSnapshot is null)
        {
            _sessionSnapshot = BuildOrderedLayouts();
            _sessionHighlightIndex = _sessionSnapshot.Count > 1 ? 1 : 0;
            _sessionMode = SessionMode.Immediate;
        }
        else
        {
            _sessionHighlightIndex = (_sessionHighlightIndex + 1) % _sessionSnapshot.Count;
        }

        var target = _sessionSnapshot[_sessionHighlightIndex];
        var hud = new HudSnapshot(_sessionSnapshot, _sessionHighlightIndex, IsVisible: true);
        return new SwitchAction(CommitNow: true, target, hud);
    }

    public SwitchAction? BeginOrStepHoldSelection()
    {
        if (_mruOrder.Count < 2) return null;

        if (_sessionMode != SessionMode.DeferredHold || _sessionSnapshot is null)
        {
            _sessionSnapshot = BuildOrderedLayouts();
            _sessionHighlightIndex = _sessionSnapshot.Count > 1 ? 1 : 0;
            _sessionMode = SessionMode.DeferredHold;
        }
        else
        {
            _sessionHighlightIndex = (_sessionHighlightIndex + 1) % _sessionSnapshot.Count;
        }

        var target = _sessionSnapshot[_sessionHighlightIndex];
        var hud = new HudSnapshot(_sessionSnapshot, _sessionHighlightIndex, IsVisible: true);
        return new SwitchAction(CommitNow: false, target, hud);
    }

    public KeyboardLayoutInfo? CommitHoldSelection()
    {
        if (_sessionMode != SessionMode.DeferredHold || _sessionSnapshot is null)
        {
            return null;
        }

        var target = _sessionSnapshot[_sessionHighlightIndex];
        PromoteToFront(target.Id);
        ClearSession();
        return target;
    }

    public HudSnapshot CancelHoldSelection()
    {
        ClearSession();
        return new HudSnapshot([], 0, IsVisible: false);
    }

    public void EndSession()
    {
        if (_sessionMode == SessionMode.Immediate && _sessionSnapshot is not null &&
            _sessionHighlightIndex >= 0 && _sessionHighlightIndex < _sessionSnapshot.Count)
        {
            PromoteToFront(_sessionSnapshot[_sessionHighlightIndex].Id);
        }
        ClearSession();
    }

    public HudSnapshot? OnExternalLayoutChanged(string activeLayoutId)
    {
        if (_sessionMode != SessionMode.None) return null;
        if (!_installedById.ContainsKey(activeLayoutId)) return null;
        if (_disabledIds.Contains(activeLayoutId)) return null;
        if (_mruOrder.Count > 0 && string.Equals(_mruOrder[0], activeLayoutId, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        PromoteToFront(activeLayoutId);
        var ordered = BuildOrderedLayouts();
        return new HudSnapshot(ordered, HighlightIndex: 0, IsVisible: true);
    }

    public HudSnapshot CreatePreviewSnapshot(int highlightIndex = 0)
    {
        var ordered = BuildOrderedLayouts();
        if (ordered.Count == 0)
        {
            ordered = InstalledLayouts.ToList();
        }
        int safeIndex = ordered.Count > 0 ? Math.Clamp(highlightIndex, 0, ordered.Count - 1) : 0;
        return new HudSnapshot(ordered, safeIndex, IsVisible: ordered.Count > 0);
    }

    private void EnforceMinimumTwoEnabled(string activeLayoutId)
    {
        if (_installedOrder.Count <= 2)
        {
            _disabledIds.Clear();
            return;
        }

        int enabledCount = _installedOrder.Count(id => !_disabledIds.Contains(id));
        if (enabledCount >= 2) return;

        if (!string.IsNullOrEmpty(activeLayoutId) && _disabledIds.Remove(activeLayoutId))
        {
            enabledCount++;
        }

        foreach (string id in _installedOrder)
        {
            if (enabledCount >= 2) break;
            if (_disabledIds.Remove(id))
            {
                enabledCount++;
            }
        }
    }

    private void RebuildMruOrder(string activeLayoutId)
    {
        var preserved = _mruOrder
            .Where(id => _installedById.ContainsKey(id) && !_disabledIds.Contains(id))
            .ToList();

        foreach (string id in _installedOrder)
        {
            if (!_disabledIds.Contains(id) && !preserved.Contains(id, StringComparer.OrdinalIgnoreCase))
            {
                preserved.Add(id);
            }
        }

        _mruOrder.Clear();
        _mruOrder.AddRange(preserved);

        if (!string.IsNullOrEmpty(activeLayoutId) && _mruOrder.Contains(activeLayoutId, StringComparer.OrdinalIgnoreCase))
        {
            PromoteToFront(activeLayoutId);
        }
    }

    private void PromoteToFront(string layoutId)
    {
        int idx = _mruOrder.FindIndex(id => string.Equals(id, layoutId, StringComparison.OrdinalIgnoreCase));
        if (idx <= 0) return;
        string item = _mruOrder[idx];
        _mruOrder.RemoveAt(idx);
        _mruOrder.Insert(0, item);
    }

    private List<KeyboardLayoutInfo> BuildOrderedLayouts() =>
        _mruOrder.Select(id => _installedById[id]).ToList();

    private void ClearSession()
    {
        _sessionSnapshot = null;
        _sessionHighlightIndex = 0;
        _sessionMode = SessionMode.None;
    }
}
