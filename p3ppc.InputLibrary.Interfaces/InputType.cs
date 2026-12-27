using System;

namespace p3ppc.InputLibrary.Interfaces
{
    [Flags]
    public enum InputType
    {
        None = 0,
        Select = 0x0001,
        L3 = 0x0002,
        R3 = 0x0004,
        Start = 0x0008,
        Up = 0x0010,
        Right = 0x0020,
        Down = 0x0040,
        Left = 0x0080,
        L2 = 0x0100,
        R2 = 0x0200,
        L1 = 0x0400,
        R1 = 0x0800,
        Triangle = 0x1000,
        Circle = 0x2000,
        Cross = 0x4000,
        Square = 0x8000
    }
}
