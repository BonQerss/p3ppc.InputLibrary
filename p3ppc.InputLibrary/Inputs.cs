using p3ppc.InputLibrary.Interfaces;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.Enums;
using System.Runtime.InteropServices;

namespace p3ppc.InputLibrary;

public unsafe sealed class Inputs : IInputHook
{
    private const int ControllerStateOffset = 0x6C0;

    private readonly IReloadedHooks _hooks;
    private IReverseWrapper<KeyboardMaskFunction>? _keyboardReverseWrapper;
    private IAsmHook? _keyboardHook;
    private IReverseWrapper<ControllerPollFunction>? _controllerReverseWrapper;
    private IAsmHook? _controllerHook;
    private int _lastKeyboardInput;
    private int _lastControllerInput;

    public Inputs(IReloadedHooks hooks)
    {
        _hooks = hooks;

        if (sizeof(DiJoystickState) != 0x50)
        {
            throw new InvalidOperationException($"Unexpected controller state size: 0x{sizeof(DiJoystickState):X}.");
        }

        Utils.SigScan("85 DB 74 05 E8 ?? ?? ?? ?? 48 63 15 ?? ?? ?? ?? 4C 8D 0D ?? ?? ?? ?? 48 C1 E2 06", "keyboard input", InstallKeyboardHook);
        Utils.SigScan("8B F8 3D 1E 00 07 80 74 ?? 3D 0C 00 07 80 75 ??", "controller input result", InstallControllerHook);
    }

    public event OnInputEvent OnInput = null!;

    private void InstallKeyboardHook(nuint address)
    {
        string[] asm =
        {
            "use64",
            "pushfq",
            "push rax",
            "push rcx",
            "push rdx",
            "push r8",
            "push r9",
            "push r10",
            "push r11",
            "mov ecx, ebx",
            "sub rsp, 20h",
            _hooks.Utilities.GetAbsoluteCallMnemonics(KeyboardMaskReceived, out _keyboardReverseWrapper),
            "add rsp, 20h",
            "pop r11",
            "pop r10",
            "pop r9",
            "pop r8",
            "pop rdx",
            "pop rcx",
            "pop rax",
            "popfq"
        };

        _keyboardHook = _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.ExecuteFirst).Activate();
        Utils.LogDebug("Installed the keyboard input hook.");
    }

    private void InstallControllerHook(nuint address)
    {
        string[] asm =
        {
            "use64",
            "pushfq",
            "push rax",
            "push rcx",
            "push rdx",
            "push r8",
            "push r9",
            "push r10",
            "push r11",
            $"lea rcx, [rbx+{ControllerStateOffset:X}h]",
            "mov edx, eax",
            "sub rsp, 20h",
            _hooks.Utilities.GetAbsoluteCallMnemonics(ControllerStateReceived, out _controllerReverseWrapper),
            "add rsp, 20h",
            "pop r11",
            "pop r10",
            "pop r9",
            "pop r8",
            "pop rdx",
            "pop rcx",
            "pop rax",
            "popfq"
        };

        _controllerHook = _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.ExecuteFirst).Activate();
        Utils.LogDebug("Controller input hook ready.");
    }

    private void KeyboardMaskReceived(int currentInput)
    {
        if (currentInput == _lastKeyboardInput)
        {
            return;
        }

        if (currentInput != 0)
        {
            InputHappened(currentInput, true, true);
        }
        else if (_lastKeyboardInput != 0)
        {
            InputHappened(0, false, true);
        }

        _lastKeyboardInput = currentInput;
    }

    private void ControllerStateReceived(nuint stateAddress, int result)
    {
        if (result < 0 || stateAddress == 0)
        {
            ReleaseControllerInput();
            return;
        }

        int currentInput = BuildControllerInput((DiJoystickState*)stateAddress);
        if (currentInput == _lastControllerInput)
        {
            return;
        }

        if (currentInput != 0)
        {
            InputHappened(currentInput, true, false);
        }
        else if (_lastControllerInput != 0)
        {
            InputHappened(0, false, false);
        }

        _lastControllerInput = currentInput;
    }

    private void ReleaseControllerInput()
    {
        if (_lastControllerInput != 0)
        {
            InputHappened(0, false, false);
        }

        _lastControllerInput = 0;
    }

    private static int BuildControllerInput(DiJoystickState* state)
    {
        int input = 0;
        AddIfPressed(ref input, state->Buttons[0], Input.Cross);
        AddIfPressed(ref input, state->Buttons[1], Input.Circle);
        AddIfPressed(ref input, state->Buttons[2], Input.Square);
        AddIfPressed(ref input, state->Buttons[3], Input.Triangle);
        AddIfPressed(ref input, state->Buttons[4], Input.LB);
        AddIfPressed(ref input, state->Buttons[5], Input.RB);
        AddIfPressed(ref input, state->Buttons[6], Input.Select);
        AddIfPressed(ref input, state->Buttons[7], Input.Start);
        AddPov(ref input, state->Pov[0]);
        return input;
    }

    private static void AddIfPressed(ref int input, byte button, Input mappedInput)
    {
        if ((button & 0x80) != 0)
        {
            input |= (int)mappedInput;
        }
    }

    private static void AddPov(ref int input, uint pov)
    {
        if ((pov & 0xFFFF) == 0xFFFF)
        {
            return;
        }

        if (pov >= 31500 || pov <= 4500)
        {
            input |= (int)Input.Up;
        }
        if (pov >= 4500 && pov <= 13500)
        {
            input |= (int)Input.Right;
        }
        if (pov >= 13500 && pov <= 22500)
        {
            input |= (int)Input.Down;
        }
        if (pov >= 22500 && pov <= 31500)
        {
            input |= (int)Input.Left;
        }
    }

    private void InputHappened(int input, bool risingEdge, bool keyboard)
    {
        Utils.LogDebug($"{(keyboard ? "Keyboard" : "Controller")}: {FormatInputs(input)} {(risingEdge ? "pressed" : "released")}.");
        OnInput?.Invoke(input, risingEdge, keyboard);
    }

    private static string FormatInputs(int inputMask)
    {
        var names = new List<string>();
        foreach (Input input in Enum.GetValues<Input>())
        {
            int value = (int)input;
            if (value != 0 && (inputMask & value) != 0)
            {
                names.Add(input.ToString());
            }
        }

        return names.Count > 0 ? string.Join(" + ", names) : $"0x{inputMask:X}";
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void KeyboardMaskFunction(int currentInput);
    private delegate void ControllerPollFunction(nuint stateAddress, int result);

    [Flags]
    private enum Input
    {
        Select = 0x1,
        Start = 0x8,
        Up = 0x10,
        Right = 0x20,
        Down = 0x40,
        Left = 0x80,
        LB = 0x400,
        RB = 0x800,
        Triangle = 0x1000,
        Circle = 0x2000,
        Cross = 0x4000,
        Square = 0x8000
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct DiJoystickState
    {
        public int X;
        public int Y;
        public int Z;
        public int RotationX;
        public int RotationY;
        public int RotationZ;
        public int Slider0;
        public int Slider1;
        public fixed uint Pov[4];
        public fixed byte Buttons[32];
    }
}
