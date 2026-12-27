using p3ppc.InputLibrary.Interfaces;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using System.Runtime.InteropServices;

namespace p3ppc.InputLibrary;

public unsafe sealed class Inputs : IInputHook
{
    private readonly IReloadedHooks _hooks;
    private IHook<ApplyKeybindsDelegate>? _applyKeybindsHook;
    private int _keyboard;
    private int _controller;
    private int _consumed;

    public Inputs(IReloadedHooks hooks)
    {
        _hooks = hooks;
        Utils.SigScan("48 89 4C 24 08 56 41 55 41 56 48 83 EC 70 4C 8B E9 48 89 7C 24 60 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 41 0F 10 45 00", "ApplyKeybinds", address =>
        {
            _applyKeybindsHook = _hooks.CreateHook<ApplyKeybindsDelegate>(ApplyKeybinds, (long)address).Activate();
        });
    }

    public event OnInputEvent? OnInput;

    public int Held => _keyboard | _controller;

    public void Consume(int buttons) => _consumed |= buttons;

    private void ApplyKeybinds(PadData* pad)
    {
        // The controller mask arrives already mapped to button flags. Running the keybinds once without it gives the
        // keyboard on its own, then once with it gives the mask the game would normally get.
        int controller = pad->Buttons;
        pad->Buttons = 0;
        _applyKeybindsHook!.OriginalFunction(pad);
        int keyboard = pad->Buttons;
        pad->Buttons = controller;
        _applyKeybindsHook.OriginalFunction(pad);

        try
        {
            Update(ref _keyboard, keyboard, true);
            Update(ref _controller, controller, false);
        }
        catch (Exception e)
        {
            Utils.LogError("An input handler failed", e);
        }

        _consumed &= _keyboard | _controller;
        pad->Buttons &= ~_consumed;
    }

    private void Update(ref int last, int current, bool keyboard)
    {
        if (current == last)
        {
            return;
        }

        last = current;
        Utils.LogDebug($"{(keyboard ? "Keyboard" : "Controller")}: {(current == 0 ? "released" : (InputType)current)}.");
        OnInput?.Invoke(current, current != 0, keyboard);
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct PadData
    {
        [FieldOffset(4)]
        public int Buttons;
    }

    [Function(CallingConventions.Microsoft)]
    private delegate void ApplyKeybindsDelegate(PadData* pad);
}
