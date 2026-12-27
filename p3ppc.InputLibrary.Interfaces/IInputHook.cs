namespace p3ppc.InputLibrary.Interfaces
{
    public interface IInputHook
    {
        event OnInputEvent OnInput;

        void Consume(int buttons);

        int Held { get; }
    }

    public delegate void OnInputEvent(int input, bool risingEdge, bool keyboard);
}
