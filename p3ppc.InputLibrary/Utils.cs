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

    public static void Initialise(ILogger logger, Config config)
    {
        _logger = logger;
        _config = config;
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

    public static void LogError(string message) => _logger?.WriteLine($"{Prefix} {message}", Color.Red);

    public static void LogError(string message, Exception exception) => _logger?.WriteLine($"{Prefix} {message}: {exception.Message}", Color.Red);

    public static void SigScan(string pattern, string name, Action<nuint> onFound)
    {
        try
        {
            using Process process = Process.GetCurrentProcess();
            ProcessModule module = process.MainModule!;
            using var scanner = new Scanner(process, module);
            var result = scanner.FindPattern(pattern);
            if (!result.Found)
            {
                LogError($"Couldn't find {name}, so input won't work.");
                return;
            }

            onFound((nuint)module.BaseAddress + (nuint)result.Offset);
        }
        catch (Exception exception)
        {
            LogError($"Couldn't set up {name}", exception);
        }
    }
}
