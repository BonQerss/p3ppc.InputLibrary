using p3ppc.InputLibrary.Configuration;
using Reloaded.Memory.Sigscan;
using Reloaded.Mod.Interfaces;
using System.Diagnostics;
using System.Drawing;

namespace p3ppc.InputLibrary;

internal static class Utils
{
    private const string Prefix = "[P3P Input Library]";

    private static ILogger? _logger;
    private static Config _config = new();
    private static ProcessModule? _module;

    public static void Initialise(ILogger logger, Config config)
    {
        _logger = logger;
        _config = config;
        _module = Process.GetCurrentProcess().MainModule ?? throw new InvalidOperationException("The P3P main module is unavailable.");
    }

    public static void UpdateConfiguration(Config config) => _config = config;

    public static void Log(string message) => _logger?.WriteLine($"{Prefix} {message}");

    public static void LogDebug(string message)
    {
        if (_config.DebugEnabled)
        {
            Log(message);
        }
    }

    public static void LogError(string message) => _logger?.WriteLine($"{Prefix} ERROR: {message}", Color.Red);

    public static void LogError(string message, Exception exception) => _logger?.WriteLine($"{Prefix} ERROR: {message}: {exception.Message}", Color.Red);

    public static void SigScan(string pattern, string name, Action<nuint> onFound)
    {
        try
        {
            using Process process = Process.GetCurrentProcess();
            using var scanner = new Scanner(process, _module!);
            var result = scanner.FindPattern(pattern);

            if (!result.Found)
            {
                LogError($"Could not find {name}.");
                return;
            }

            nuint address = (nuint)_module!.BaseAddress + (nuint)result.Offset;
            LogDebug($"Resolved {name}.");
            onFound(address);
        }
        catch (Exception exception)
        {
            LogError($"Failed to scan for {name}.", exception);
        }
    }
}
