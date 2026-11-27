using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Piensa.Core.Models;
using Piensa.Core.Services;

namespace Piensa.App.Interop;

/// <summary>
/// Low-level WH_KEYBOARD_LL hook supporting Smart Caps Lock, single-key shortcuts with repeat guard,
/// typing-aware MRU commit, modifier-hold HUD selection, Esc cancellation, and custom shortcut recording.
/// </summary>
internal sealed class GlobalKeyboardHook : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly SmartCapsLockController _capsController;
    private readonly DispatcherTimer _capsHoldTimer;
    private readonly NativeMethods.LowLevelKeyboardProc _hookProc;

    private nint _hookHandle;
    private ShortcutBinding _binding = ShortcutBinding.CapsLockPreset;
    private bool _isPaused;
    private bool _isRecording;
    private bool _isSingleKeyDown;

    // Hold-selection state for modifier combos
    private bool _modifierHoldSessionActive;
    private bool _modifierComboArmed;
    private bool _otherKeyPressedDuringMods;

    public Func<bool>? ShouldNotifyTypingActivity { get; set; }

    public event Action? ImmediateStepRequested;
    public event Action? HoldStepRequested;
    public event Action? HoldCommitRequested;
    public event Action? HoldCancelRequested;
    public event Action? TypingActivityDetected;
    public event Action<bool>? CapsLockHoldToggled;
    public event Action<ShortcutBinding>? CustomShortcutCaptured;
    public event Action? RecordingCancelled;

    public GlobalKeyboardHook(Dispatcher dispatcher, SmartCapsLockController capsController)
    {
        _dispatcher = dispatcher;
        _capsController = capsController;
        _hookProc = HookCallback;

        _capsHoldTimer = new DispatcherTimer(DispatcherPriority.Send, _dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(_capsController.HoldThresholdMs + 15)
        };
        _capsHoldTimer.Tick += OnCapsHoldTimerTick;
    }

    public void Install()
    {
        if (_hookHandle != nint.Zero) return;
        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule;
        nint modHandle = NativeMethods.GetModuleHandle(module?.ModuleName);
        _hookHandle = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _hookProc, modHandle, 0);
    }

    public void UpdateBinding(ShortcutBinding binding, int capsHoldMs)
    {
        _binding = binding;
        _capsController.HoldThresholdMs = capsHoldMs;
        _capsHoldTimer.Interval = TimeSpan.FromMilliseconds(capsHoldMs + 15);
        ResetTransientState();
    }

    public void SetPaused(bool paused)
    {
        _isPaused = paused;
        if (paused) ResetTransientState();
    }

    public void BeginRecording()
    {
        _isRecording = true;
        ResetTransientState();
    }

    public void CancelRecording()
    {
        _isRecording = false;
    }

    private void ResetTransientState()
    {
        _capsHoldTimer.Stop();
        _capsController.Reset();
        _isSingleKeyDown = false;
        _modifierHoldSessionActive = false;
        _modifierComboArmed = false;
        _otherKeyPressedDuringMods = false;
    }

    private void OnCapsHoldTimerTick(object? sender, EventArgs e)
    {
        _capsHoldTimer.Stop();
        long now = Environment.TickCount64;
        if (_capsController.OnHoldTimerElapsed(now))
        {
            bool nextCapsState = !TsfProfileSwitcher.IsCapsLockCurrentlyOn();
            TsfProfileSwitcher.SendSyntheticCapsLockToggle();
            CapsLockHoldToggled?.Invoke(nextCapsState);
        }
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode < 0)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        var kb = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);

        // Never intercept our own synthetic SendInput calls
        if ((kb.flags & (NativeMethods.LLKHF_INJECTED | NativeMethods.LLKHF_LOWER_IL_INJECTED)) != 0)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        int msg = unchecked((int)wParam.ToInt64());
        bool isKeyDown = msg is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN;
        bool isKeyUp = msg is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP;
        int vk = unchecked((int)kb.vkCode);

        if (_isRecording)
        {
            if (HandleRecorderKey(vk, isKeyDown))
            {
                return 1;
            }
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        if (_isPaused)
        {
            return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        // Cancel active modifier-hold HUD session on Escape
        if (_modifierHoldSessionActive && isKeyDown && vk == NativeMethods.VK_ESCAPE)
        {
            _modifierHoldSessionActive = false;
            _modifierComboArmed = false;
            _dispatcher.BeginInvoke(() => HoldCancelRequested?.Invoke());
            return 1;
        }

        bool handled = false;
        if (_binding.IsCapsLock)
        {
            handled = HandleSmartCapsLock(vk, isKeyDown, isKeyUp);
        }
        else if (_binding.IsModifierOnlyCombo)
        {
            HandleModifierOnlyCombo(vk, isKeyDown, isKeyUp);
        }
        else if (_binding.IsModifierCombo)
        {
            handled = HandleModifierPlusKeyCombo(vk, isKeyDown, isKeyUp);
        }
        else
        {
            handled = HandleSingleNonCapsKey(vk, isKeyDown, isKeyUp);
        }

        if (handled)
        {
            return 1;
        }

        // End active quick-tap HUD session immediately when user begins typing another key
        if (isKeyDown && !ShortcutBinding.IsModifierVirtualKey(vk) && ShouldNotifyTypingActivity?.Invoke() == true)
        {
            _dispatcher.BeginInvoke(() => TypingActivityDetected?.Invoke());
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private bool HandleRecorderKey(int vk, bool isKeyDown)
    {
        if (!isKeyDown) return true;

        if (vk == NativeMethods.VK_ESCAPE)
        {
            _isRecording = false;
            _dispatcher.BeginInvoke(() => RecordingCancelled?.Invoke());
            return true;
        }

        if (ShortcutBinding.IsModifierVirtualKey(vk))
        {
            return false;
        }

        GetModifierStates(out bool c, out bool a, out bool s, out bool w);
        var captured = NormalizeCapturedShortcut(vk, c, a, s, w);
        _isRecording = false;
        _dispatcher.BeginInvoke(() => CustomShortcutCaptured?.Invoke(captured));
        return true;
    }

    private static ShortcutBinding NormalizeCapturedShortcut(int vk, bool ctrl, bool alt, bool shift, bool win)
    {
        if (!ctrl && !alt && !shift && !win)
        {
            if (vk == ShortcutBinding.VkCapsLock) return ShortcutBinding.CapsLockPreset;
            if (vk == ShortcutBinding.VkOem3) return ShortcutBinding.GraveAccentPreset;
        }
        if (ctrl && !alt && !shift && !win && vk == ShortcutBinding.VkSpace)
        {
            return ShortcutBinding.CtrlSpacePreset;
        }
        return new ShortcutBinding(ShortcutPreset.Custom, vk, ctrl, alt, shift, win);
    }

    private bool HandleSmartCapsLock(int vk, bool isKeyDown, bool isKeyUp)
    {
        if (vk != NativeMethods.VK_CAPITAL)
        {
            return false;
        }

        GetModifierStates(out bool ctrl, out bool alt, out bool shift, out bool win);
        if ((ctrl || alt || shift || win) && !_capsController.IsKeyDown)
        {
            return false;
        }

        long now = Environment.TickCount64;
        if (isKeyDown)
        {
            var decision = _capsController.OnCapsKeyDown(now);
            if (decision.ShouldStartHoldTimer)
            {
                _dispatcher.BeginInvoke(() => _capsHoldTimer.Start());
            }
            return decision.SuppressKey;
        }

        if (isKeyUp)
        {
            _dispatcher.BeginInvoke(() => _capsHoldTimer.Stop());
            var up = _capsController.OnCapsKeyUp(now);
            if (up.ToggleRealCapsLock)
            {
                bool nextCaps = !TsfProfileSwitcher.IsCapsLockCurrentlyOn();
                _dispatcher.BeginInvoke(() =>
                {
                    TsfProfileSwitcher.SendSyntheticCapsLockToggle();
                    CapsLockHoldToggled?.Invoke(nextCaps);
                });
            }
            else if (up.SwitchLanguage)
            {
                _dispatcher.BeginInvoke(() => ImmediateStepRequested?.Invoke());
            }
            return up.SuppressKey;
        }

        return false;
    }

    private bool HandleSingleNonCapsKey(int vk, bool isKeyDown, bool isKeyUp)
    {
        if (vk != _binding.VirtualKey)
        {
            return false;
        }

        GetModifierStates(out bool ctrl, out bool alt, out bool shift, out bool win);
        if (ctrl || alt || shift || win)
        {
            if (_isSingleKeyDown && isKeyUp)
            {
                _isSingleKeyDown = false;
                return true;
            }
            return false;
        }

        if (isKeyDown)
        {
            // Ignore OS key-repeat events while held down
            if (!_isSingleKeyDown)
            {
                _isSingleKeyDown = true;
                _dispatcher.BeginInvoke(() => ImmediateStepRequested?.Invoke());
            }
            return true;
        }

        if (isKeyUp)
        {
            _isSingleKeyDown = false;
            return true;
        }

        return false;
    }

    private bool HandleModifierPlusKeyCombo(int vk, bool isKeyDown, bool isKeyUp)
    {
        if (_modifierHoldSessionActive && isKeyUp && ShortcutBinding.IsModifierVirtualKey(vk))
        {
            if (!AreRequiredModifiersDownAfterRelease(vk))
            {
                _modifierHoldSessionActive = false;
                _dispatcher.BeginInvoke(() => HoldCommitRequested?.Invoke());
            }
            return false;
        }

        if (vk != _binding.VirtualKey)
        {
            return false;
        }

        if (isKeyDown && AreExactModifiersDown())
        {
            _modifierHoldSessionActive = true;
            _dispatcher.BeginInvoke(() => HoldStepRequested?.Invoke());
            return true;
        }

        return isKeyUp && _modifierHoldSessionActive;
    }

    private void HandleModifierOnlyCombo(int vk, bool isKeyDown, bool isKeyUp)
    {
        if (!ShortcutBinding.IsModifierVirtualKey(vk))
        {
            if (isKeyDown)
            {
                _otherKeyPressedDuringMods = true;
                if (_modifierHoldSessionActive)
                {
                    _modifierHoldSessionActive = false;
                    _modifierComboArmed = false;
                    _dispatcher.BeginInvoke(() => HoldCancelRequested?.Invoke());
                }
            }
            return;
        }

        if (isKeyDown)
        {
            if (AreExactModifiersDownIncluding(vk) && !_otherKeyPressedDuringMods)
            {
                if (!_modifierComboArmed)
                {
                    _modifierComboArmed = true;
                    _modifierHoldSessionActive = true;
                    _dispatcher.BeginInvoke(() => HoldStepRequested?.Invoke());
                }
            }
            else if (!AnyRequiredModifierDownExcept(vk))
            {
                _otherKeyPressedDuringMods = false;
            }
        }
        else if (isKeyUp)
        {
            if (_modifierHoldSessionActive && !AreRequiredModifiersDownAfterRelease(vk))
            {
                _modifierHoldSessionActive = false;
                _modifierComboArmed = false;
                _otherKeyPressedDuringMods = false;
                _dispatcher.BeginInvoke(() => HoldCommitRequested?.Invoke());
            }
            else if (!AnyModifierDownAfterRelease(vk))
            {
                _otherKeyPressedDuringMods = false;
                _modifierComboArmed = false;
            }
        }
    }

    private static bool IsVkDown(int vk) => (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0;

    private static void GetModifierStates(out bool ctrl, out bool alt, out bool shift, out bool win)
    {
        ctrl = IsVkDown(NativeMethods.VK_LCONTROL) || IsVkDown(NativeMethods.VK_RCONTROL) || IsVkDown(NativeMethods.VK_CONTROL);
        alt = IsVkDown(NativeMethods.VK_LMENU) || IsVkDown(NativeMethods.VK_RMENU) || IsVkDown(NativeMethods.VK_MENU);
        shift = IsVkDown(NativeMethods.VK_LSHIFT) || IsVkDown(NativeMethods.VK_RSHIFT) || IsVkDown(NativeMethods.VK_SHIFT);
        win = IsVkDown(NativeMethods.VK_LWIN) || IsVkDown(NativeMethods.VK_RWIN);
    }

    private bool AreExactModifiersDown()
    {
        GetModifierStates(out bool ctrl, out bool alt, out bool shift, out bool win);
        return ctrl == _binding.Ctrl && alt == _binding.Alt && shift == _binding.Shift && win == _binding.Win;
    }

    private bool AreExactModifiersDownIncluding(int justPressedVk)
    {
        GetModifierStates(out bool ctrl, out bool alt, out bool shift, out bool win);
        if (justPressedVk is NativeMethods.VK_LCONTROL or NativeMethods.VK_RCONTROL or NativeMethods.VK_CONTROL) ctrl = true;
        if (justPressedVk is NativeMethods.VK_LMENU or NativeMethods.VK_RMENU or NativeMethods.VK_MENU) alt = true;
        if (justPressedVk is NativeMethods.VK_LSHIFT or NativeMethods.VK_RSHIFT or NativeMethods.VK_SHIFT) shift = true;
        if (justPressedVk is NativeMethods.VK_LWIN or NativeMethods.VK_RWIN) win = true;
        return ctrl == _binding.Ctrl && alt == _binding.Alt && shift == _binding.Shift && win == _binding.Win;
    }

    private bool AreRequiredModifiersDownAfterRelease(int releasedVk)
    {
        bool ctrl = IsModifierRemaining(NativeMethods.VK_LCONTROL, NativeMethods.VK_RCONTROL, releasedVk);
        bool alt = IsModifierRemaining(NativeMethods.VK_LMENU, NativeMethods.VK_RMENU, releasedVk);
        bool shift = IsModifierRemaining(NativeMethods.VK_LSHIFT, NativeMethods.VK_RSHIFT, releasedVk);
        bool win = IsModifierRemaining(NativeMethods.VK_LWIN, NativeMethods.VK_RWIN, releasedVk);

        if (_binding.Ctrl && !ctrl) return false;
        if (_binding.Alt && !alt) return false;
        if (_binding.Shift && !shift) return false;
        if (_binding.Win && !win) return false;
        return true;
    }

    private bool AnyRequiredModifierDownExcept(int vk)
    {
        GetModifierStates(out bool ctrl, out bool alt, out bool shift, out bool win);
        return ctrl || alt || shift || win;
    }

    private static bool AnyModifierDownAfterRelease(int releasedVk) =>
        IsModifierRemaining(NativeMethods.VK_LCONTROL, NativeMethods.VK_RCONTROL, releasedVk) ||
        IsModifierRemaining(NativeMethods.VK_LMENU, NativeMethods.VK_RMENU, releasedVk) ||
        IsModifierRemaining(NativeMethods.VK_LSHIFT, NativeMethods.VK_RSHIFT, releasedVk) ||
        IsModifierRemaining(NativeMethods.VK_LWIN, NativeMethods.VK_RWIN, releasedVk);

    private static bool IsModifierRemaining(int leftVk, int rightVk, int releasedVk)
    {
        bool left = leftVk != releasedVk && IsVkDown(leftVk);
        bool right = rightVk != releasedVk && IsVkDown(rightVk);
        return left || right;
    }

    public void Dispose()
    {
        _capsHoldTimer.Stop();
        if (_hookHandle != nint.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = nint.Zero;
        }
    }
}
