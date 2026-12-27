using p3ppc.InputLibrary.Configuration;
using p3ppc.InputLibrary.Interfaces;
using p3ppc.InputLibrary.Template;
using Reloaded.Hooks.ReloadedII.Interfaces;

namespace p3ppc.InputLibrary;

public class Mod : ModBase
{
    private readonly Inputs _inputs = null!;
    private Config _configuration = null!;

    public Mod(ModContext context)
    {
        _configuration = context.Configuration;
        Utils.Initialise(context.Logger, _configuration);

        if (!context.ModLoader.GetController<IReloadedHooks>().TryGetTarget(out var hooks) || hooks is null)
        {
            Utils.LogError("Reloaded.Hooks is unavailable.");
            return;
        }

        _inputs = new Inputs(hooks);
        context.ModLoader.AddOrReplaceController<IInputHook>(context.Owner, _inputs);
        Utils.LogDebug("Input controller ready.");
    }

    public override void ConfigurationUpdated(Config configuration)
    {
        _configuration = configuration;
        Utils.UpdateConfiguration(configuration);
    }

    public Mod() { }
}
