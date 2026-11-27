using Piensa.Core.Models;
using Piensa.Core.Services;
using Xunit;

namespace Piensa.Core.Tests;

public sealed class LanguageSwitcherEngineTests
{
    private static readonly KeyboardLayoutInfo En = LayoutCatalog.FromHkl((nint)0x04090409);
    private static readonly KeyboardLayoutInfo Th = LayoutCatalog.FromHkl((nint)0x041E041E);
    private static readonly KeyboardLayoutInfo La = LayoutCatalog.FromHkl((nint)0x04540454);
    private static readonly KeyboardLayoutInfo Zh = LayoutCatalog.FromHkl((nint)0x08040804);

    [Fact]
    public void QuickTap_AlternatesBetweenTwoMostRecentlyUsedLanguages()
    {
        var engine = new LanguageSwitcherEngine();
        engine.SyncInstalledLayouts([En, Th, La, Zh], activeLayoutId: En.Id, disabledIds: []);

        // First quick tap from EN -> TH (initial index 1)
        var step1 = engine.TriggerStepImmediate();
        Assert.NotNull(step1);
        Assert.True(step1!.CommitNow);
        Assert.Equal(Th.Id, step1.TargetLayout.Id);
        engine.EndSession(); // TH is now MRU[0], EN is MRU[1]

        // Second quick tap from TH -> bounces straight back to EN!
        var step2 = engine.TriggerStepImmediate();
        Assert.NotNull(step2);
        Assert.Equal(En.Id, step2!.TargetLayout.Id);
        engine.EndSession(); // EN is MRU[0], TH is MRU[1]

        // External switch to Lao -> LA becomes MRU[0], EN becomes MRU[1]
        var ext = engine.OnExternalLayoutChanged(La.Id);
        Assert.NotNull(ext);
        Assert.Equal(La.Id, ext!.OrderedLayouts[0].Id);

        // Quick tap from LA -> switches straight to EN (skipping TH/ZH)!
        var step3 = engine.TriggerStepImmediate();
        Assert.NotNull(step3);
        Assert.Equal(En.Id, step3!.TargetLayout.Id);
    }

    [Fact]
    public void RapidRepeat_StepsLeftToRightAcrossFrozenStrip_AndPromotesFinalChoice()
    {
        var engine = new LanguageSwitcherEngine();
        engine.SyncInstalledLayouts([En, Th, La, Zh], activeLayoutId: En.Id, disabledIds: []);

        var a1 = engine.TriggerStepImmediate(); // index 1 -> TH
        var a2 = engine.TriggerStepImmediate(); // index 2 -> LA
        var a3 = engine.TriggerStepImmediate(); // index 3 -> ZH

        Assert.Equal(1, a1!.Snapshot.HighlightIndex);
        Assert.Equal(2, a2!.Snapshot.HighlightIndex);
        Assert.Equal(3, a3!.Snapshot.HighlightIndex);
        Assert.Equal(Zh.Id, a3.TargetLayout.Id);

        engine.EndSession(); // ZH promoted to MRU[0], EN stays at MRU[1]

        var next = engine.TriggerStepImmediate();
        Assert.Equal(En.Id, next!.TargetLayout.Id);
    }

    [Fact]
    public void TypingEndsImmediateSession_SoNextTapBouncesBetweenTwoMostRecentLanguages()
    {
        var engine = new LanguageSwitcherEngine();
        engine.SyncInstalledLayouts([En, Th, La, Zh], activeLayoutId: En.Id, disabledIds: []);

        // Quick tap 1: EN -> TH (session still open while HUD shows)
        var s1 = engine.TriggerStepImmediate();
        Assert.Equal(Th.Id, s1!.TargetLayout.Id);

        // User starts typing immediately -> ends session and commits TH as MRU[0], EN as MRU[1]
        engine.EndSession();

        // Next quick tap while user types in TH -> MUST bounce right back to EN (not jump to LA!)
        var s2 = engine.TriggerStepImmediate();
        Assert.Equal(En.Id, s2!.TargetLayout.Id);
    }

    [Fact]
    public void HoldSelection_DefersCommitUntilRelease_AndSupportsEscCancel()
    {
        var engine = new LanguageSwitcherEngine();
        engine.SyncInstalledLayouts([En, Th, La], activeLayoutId: En.Id, disabledIds: []);

        var step1 = engine.BeginOrStepHoldSelection();
        Assert.NotNull(step1);
        Assert.False(step1!.CommitNow);
        Assert.Equal(Th.Id, step1.TargetLayout.Id);

        var step2 = engine.BeginOrStepHoldSelection();
        Assert.False(step2!.CommitNow);
        Assert.Equal(La.Id, step2.TargetLayout.Id);

        // Cancel with Esc -> preserves EN as active MRU[0]
        var cancelHud = engine.CancelHoldSelection();
        Assert.False(cancelHud.IsVisible);
        Assert.Equal(En.Id, engine.EnabledLayouts[0].Id);

        // Now hold and commit LA
        engine.BeginOrStepHoldSelection();
        engine.BeginOrStepHoldSelection();
        var committed = engine.CommitHoldSelection();
        Assert.Equal(La.Id, committed?.Id);
        Assert.Equal(La.Id, engine.EnabledLayouts[0].Id);
    }

    [Fact]
    public void MinimumTwoLayoutsGuard_PreventsDisablingBelowTwo_AndPrunesStaleIds()
    {
        var engine = new LanguageSwitcherEngine();
        var sanitized = engine.SyncInstalledLayouts(
            [En, Th, La],
            activeLayoutId: En.Id,
            disabledIds: [La.Id, "0xDEADBEEF", Th.Id]); // tried to disable 2 of 3 + stale ID

        // Stale ID removed and at least 2 layouts kept enabled
        Assert.DoesNotContain("0xDEADBEEF", sanitized);
        Assert.True(engine.EnabledLayouts.Count >= 2);

        // With 2 enabled, disabling another must fail
        var toDisable = engine.EnabledLayouts[1].Id;
        Assert.False(engine.CanToggleLayout(toDisable, desiredEnabled: false));
        Assert.False(engine.SetLayoutEnabled(toDisable, enabled: false, activeLayoutId: En.Id));
    }
}
