namespace Piensa.Core.Services;

public readonly record struct CapsDownDecision(bool SuppressKey, bool ShouldStartHoldTimer);

public readonly record struct CapsUpDecision(bool SuppressKey, bool SwitchLanguage, bool ToggleRealCapsLock);

/// <summary>
/// Deterministic tap-vs-hold state machine for Smart Caps Lock.
/// Tap (&lt; threshold) switches language without toggling Caps Lock; Hold (&gt;= threshold) toggles real Caps Lock once.
/// </summary>
public sealed class SmartCapsLockController
{
    public int HoldThresholdMs { get; set; }

    private bool _isKeyDown;
    private bool _holdTriggered;
    private long _downTimestampMs;

    public SmartCapsLockController(int holdThresholdMs = 350)
    {
        HoldThresholdMs = holdThresholdMs;
    }

    public bool IsKeyDown => _isKeyDown;

    public CapsDownDecision OnCapsKeyDown(long nowMs)
    {
        if (_isKeyDown)
        {
            // Ignore OS key-repeat events while user continues holding Caps Lock
            return new CapsDownDecision(SuppressKey: true, ShouldStartHoldTimer: false);
        }

        _isKeyDown = true;
        _holdTriggered = false;
        _downTimestampMs = nowMs;
        return new CapsDownDecision(SuppressKey: true, ShouldStartHoldTimer: true);
    }

    public bool OnHoldTimerElapsed(long nowMs)
    {
        if (!_isKeyDown || _holdTriggered)
        {
            return false;
        }

        if ((nowMs - _downTimestampMs) < HoldThresholdMs)
        {
            return false;
        }

        _holdTriggered = true;
        return true;
    }

    public CapsUpDecision OnCapsKeyUp(long nowMs)
    {
        if (!_isKeyDown)
        {
            return new CapsUpDecision(SuppressKey: false, SwitchLanguage: false, ToggleRealCapsLock: false);
        }

        bool elapsedReached = (nowMs - _downTimestampMs) >= HoldThresholdMs;
        bool switchLanguage = !_holdTriggered && !elapsedReached;
        bool toggleOnUp = !_holdTriggered && elapsedReached;

        _isKeyDown = false;
        _holdTriggered = false;

        return new CapsUpDecision(
            SuppressKey: true,
            SwitchLanguage: switchLanguage,
            ToggleRealCapsLock: toggleOnUp);
    }

    public void Reset()
    {
        _isKeyDown = false;
        _holdTriggered = false;
        _downTimestampMs = 0;
    }
}
