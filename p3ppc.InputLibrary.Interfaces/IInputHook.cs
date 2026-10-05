namespace p3ppc.InputLibrary.Interfaces
{
    public interface IInputHook
    {
        event OnInputEvent OnInput;
    }

    public delegate void OnInputEvent(int input, bool risingEdge, bool keyboard);
}
