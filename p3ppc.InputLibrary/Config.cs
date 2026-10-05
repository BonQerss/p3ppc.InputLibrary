using p3ppc.InputLibrary.Template.Configuration;
using System.ComponentModel;

namespace p3ppc.InputLibrary.Configuration;

public class Config : Configurable<Config>
{
    [DisplayName("Enable Debug Logging")]
    [Description("Writes detailed input and hook information to the Reloaded-II console.")]
    [DefaultValue(false)]
    public bool DebugEnabled { get; set; }
}

public class ConfiguratorMixin : ConfiguratorMixinBase { }
