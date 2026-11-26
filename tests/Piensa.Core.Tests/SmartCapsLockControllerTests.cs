using Piensa.Core.Services;
using Xunit;

namespace Piensa.Core.Tests;

public sealed class SmartCapsLockControllerTests
{
    [Fact]
    public void ShortTap_SuppressesCapsLock_AndSwitchesLanguage()
    {
        var controller = new SmartCapsLockController(holdThresholdMs: 350);

        var down = controller.OnCapsKeyDown(nowMs: 1000);
        Assert.True(down.SuppressKey);
        Assert.True(down.ShouldStartHoldTimer);

        var up = controller.OnCapsKeyUp(nowMs: 1120);
        Assert.True(up.SuppressKey);
        Assert.True(up.SwitchLanguage);
        Assert.False(up.ToggleRealCapsLock);
    }

    [Fact]
    public void HoldWithKeyRepeatStorm_TogglesRealCapsLockOnce_AndSuppressesSwitchOnUp()
    {
        var controller = new SmartCapsLockController(holdThresholdMs: 350);

        var firstDown = controller.OnCapsKeyDown(nowMs: 1000);
        Assert.True(firstDown.ShouldStartHoldTimer);

        // Simulate 10 OS key-repeat WM_KEYDOWN callbacks
        for (int i = 1; i <= 10; i++)
        {
            var repeat = controller.OnCapsKeyDown(nowMs: 1000 + i * 30);
            Assert.True(repeat.SuppressKey);
            Assert.False(repeat.ShouldStartHoldTimer);
        }

        // Premature timer tick ignored
        Assert.False(controller.OnHoldTimerElapsed(nowMs: 1340));

        // Timer at threshold triggers real Caps Lock once
        Assert.True(controller.OnHoldTimerElapsed(nowMs: 1350));
        Assert.False(controller.OnHoldTimerElapsed(nowMs: 1400));

        // Key-up after hold does not switch language or toggle Caps Lock a second time
        var up = controller.OnCapsKeyUp(nowMs: 1650);
        Assert.True(up.SuppressKey);
        Assert.False(up.SwitchLanguage);
        Assert.False(up.ToggleRealCapsLock);
    }

    [Fact]
    public void Reset_MidHold_RestoresCleanTapBehavior()
    {
        var controller = new SmartCapsLockController(holdThresholdMs: 350);
        controller.OnCapsKeyDown(nowMs: 1000);

        controller.Reset();
        Assert.False(controller.IsKeyDown);

        var nextDown = controller.OnCapsKeyDown(nowMs: 2000);
        Assert.True(nextDown.ShouldStartHoldTimer);
        var nextUp = controller.OnCapsKeyUp(nowMs: 2090);
        Assert.True(nextUp.SwitchLanguage);
    }
}
